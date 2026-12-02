namespace Skyline.DataMiner.SDM.AssetManagement.Validation
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using SharedMappers.DomIds;

    using Skyline.DataMiner.Net.Messages.SLDataGateway;
    using Skyline.DataMiner.SDM.AssetManagement.Common.Extensions;
    using Skyline.DataMiner.SDM.AssetManagement.Models;
    using Skyline.DataMiner.SDM.Common.Services;
    using Skyline.DataMiner.SDM.Extensions;
    using Skyline.DataMiner.SDM.InfraOps.Common.Validation;
    using Skyline.DataMiner.Solutions.PeopleAndOrganizations.API;
    using Skyline.DataMiner.Utils.InfraOps.SharedCommonLibrary.Validations;

    /// <summary>
    /// Public validator service for AssetClass validation with comprehensive error handling.
    /// </summary>
    public class AssetClassValidator : TransitionValidatorBase<AssetClass, SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum>
    {
        private readonly SdmEntityLoader _entityLoader;
        private readonly IPeopleAndOrganizationsApi _peopleApi;


        /// <summary>
        /// Initializes a new instance of the <see cref="AssetClassValidator"/> class.
        /// </summary>
        /// <param name="entityLoader">The entity loader for querying asset classes and device types.</param>
        /// <param name="peopleApi">The People &amp; Organizations API used to validate that the manufacturer exists.</param>
        public AssetClassValidator(SdmEntityLoader entityLoader, IPeopleAndOrganizationsApi peopleApi)
        {
            _entityLoader = entityLoader ?? throw new ArgumentNullException(nameof(entityLoader));
            _peopleApi = peopleApi ?? throw new ArgumentNullException(nameof(peopleApi));
        }

        /// <summary>
        /// Validates name uniqueness — used for real-time UI validation.
        /// <para><b>Not suitable for bulk scenarios</b>: issues one DB query per call. Use <see cref="ValidatorBase{T}.ValidateBulk(List{T}, RepositoryAction)"/> instead.</para>
        /// </summary>
        public ValidationResult IsAssetClassNameValid(string name, string exceptIdentifier = null)
        {
            var result = new ValidationResult();

            if (string.IsNullOrWhiteSpace(name))
            {
                result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.Name,
                    "Asset Class Name cannot be empty or whitespace.");
                return result;
            }

            if (IsNameInUse(name, exceptIdentifier))
            {
                result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.Name,
                    $"Asset Class Name '{name}' is already in use.");
            }

            return result;
        }

        /// <summary>
        /// Validates the uniqueness of the AssetClass name for the specified <see cref="AssetClass"/> instance.
        /// Excludes the current asset class identifier from the uniqueness check.
        /// <para><b>Not suitable for bulk scenarios</b>: issues one DB query per call.         Use <see cref="ValidatorBase{T}.ValidateBulk(List{T}, RepositoryAction)"/> instead.</para>
        /// </summary>
        /// <param name="assetClass">The asset class to validate.</param>
        /// <returns>A <see cref="ValidationResult"/> indicating whether the asset class name is valid.</returns>
        public ValidationResult IsAssetClassNameValid(AssetClass assetClass)
        {
            return IsAssetClassNameValid(assetClass.Name, assetClass.Identifier);
        }

        protected override ValidationResult CreateNullEntityResult()
        {
            var result = new ValidationResult();
            result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.AssetClass, "Asset Class cannot be null.");
            return result;
        }

        protected override SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum GetState(AssetClass entity)
        {
            return entity.State;
        }

        protected override ValidationResult ValidateTransitionPath(AssetClass entity, SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum newState)
        {
            var result = new ValidationResult();
            if (!entity.IsTransitionAllowed(newState))
            {
                result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.State,
                    $"State transition from {entity.State} to {newState} is not allowed.");
            }

            return result;
        }

        protected override ValidationResult ValidateTransitionRules(AssetClass entity, SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum newState)
        {
            var result = new ValidationResult();

            if (newState != SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum.Deprecated)
            {
                return result;
            }

            if (string.IsNullOrWhiteSpace(entity.Identifier))
            {
                result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.AssetClass, "Cannot check Asset Class usage without an Asset Class identifier.");
            }
            else if (!_entityLoader.CanQueryAssets)
            {
                result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.State, "Cannot check Asset Class usage because the Asset repository is unavailable.");
            }
            else if (_entityLoader.HasNonDisposedAssetsForAssetClasses(new List<string> { entity.Identifier }))
            {
                result.AddFailReason(
                    AssetClassValidationHandler.AssetClassValidationField.State,
                    "Asset Class cannot be deprecated while non-disposed Assets use it.");
            }

            return result;
        }

        protected override List<ValidationResult> ValidateBulkNoDatabaseBusinessRules(List<AssetClass> entities)
        {
            // ============================================================
            // PHASE 1: NO DATABASE ACCESS CHECKS (BUSINESS RULES)
            // ============================================================
            return entities.Select(ValidateWithoutDatabaseAccess).ToList();
        }

        protected override List<ValidationResult> ValidateBulkNoDatabaseBatchConflicts(List<AssetClass> entities)
        {
            // ============================================================
            // PHASE 2: IN-MEMORY BATCH CONFLICT DETECTION
            // ============================================================
            return ValidateNameDuplicatesInBatch(entities);
        }

        protected override List<ValidationResult> ValidateBulkWithDatabase(List<AssetClass> entities)
        {
            // ============================================================
            // PHASE 2.5: BULK NAME UNIQUENESS CHECK AGAINST DATABASE
            // One OR-based query via Tools.RetrieveBigOrFilter — no large AND filter.
            // Phase 3 per-item check skips name when context is present.
            // ============================================================
            var results = ValidateBulkNamesAgainstDatabase(entities);

            if (results.AnyInvalid())
            {
                return results;
            }

            // ============================================================
            // PHASE 3: DATABASE ACCESS CHECKS
            // Load device types once and reuse the same map for both the
            // reference existence checks and the per-item behavioral checks,
            // avoiding a second GetDeviceTypesByDomIds query for the same data.
            // ============================================================
            var deviceTypeMap = _entityLoader.GetDeviceTypesByDomIds(
                    entities
                        .Where(ac => ac.DeviceTypeId != null && ac.DeviceTypeId.HasValue())
                        .Select(ac => ac.DeviceTypeId.Identifier)
                        .Distinct()
                        .ToList())
                .ToDictionary(dt => dt.Identifier);

            for (int assetIdx = 0; assetIdx < entities.Count; assetIdx++)
            {
                var assetClass = entities[assetIdx];

                // TODO: code duplicated in "ValidateWithDatabaseAccess". There should only be one.
                if ((assetClass.DeviceTypeIdField.Changed || assetClass.PowerSupplyField.Changed || assetClass.HeightUField.Changed) && assetClass.DeviceTypeId.HasValue())
                {
                    try
                    {
                        results[assetIdx].AddFailuresFrom(ValidateAgainstDeviceType(assetClass, deviceTypeMap));
                    }
                    catch (Exception ex)
                    {
                        var r = new ValidationResult();
                        r.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.DeviceTypeId, $"Error validating against device type: {ex.Message}");
                        results[assetIdx].AddFailuresFrom(r);
                    }
                }
            }

            if (results.AnyInvalid())
            {
                return results;
            }

            results.MergeFrom(ValidateBulkReferencesAgainstDatabase(entities, deviceTypeMap));

            return results;
        }

        protected override List<ValidationResult> ValidateBulkForDelete(List<AssetClass> assetClasses)
        {
            if (assetClasses == null || !assetClasses.Any())
            {
                return new List<ValidationResult>();
            }

            return ValidateNotInUseWhenDeleted(assetClasses);
        }

        /// <summary>
        /// Validates a state transition without executing it: the state machine path and the business rules
        /// (e.g. no Deprecated while assets not in 'Disposed' State still use the class).
        /// Use it to check a transition up front, the same way Validate is used before an Update.
        /// </summary>
        public ValidationResult ValidateTransition(AssetClass assetClass, SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum newState)
        {
            if (assetClass == null)
            {
                return CreateNullEntityResult();
            }

            if (assetClass.State == newState)
            {
                return new ValidationResult();
            }

            if (!assetClass.IsTransitionAllowed(newState))
            {
                var result = new ValidationResult();
                result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.State,
                    $"State transition from {assetClass.State} to {newState} is not allowed.");
                return result;
            }

            return ValidateTransitionRules(assetClass, newState);
        }

        /// <summary>
        /// Transition guard used by the repository; the path is already checked there.
        /// </summary>
        internal void EnsureTransitionAllowed(AssetClass assetClass, SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum newState)
        {
            var result = ValidateTransitionRules(assetClass, newState);
            if (!result.IsValid)
            {
                throw result.ToException();
            }
        }

        private ValidationResult ValidateTransitionRules(AssetClass assetClass, SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum newState)
        {
            var result = new ValidationResult();

            if (assetClass == null
                || newState != SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum.Deprecated
                || string.IsNullOrWhiteSpace(assetClass.Identifier))
            {
                return result;
            }

            if (_entityLoader.HasNonDisposedAssetsForAssetClasses(new List<string> { assetClass.Identifier }))
            {
                result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.State,
                    "Asset Class cannot be Deprecated while Assets not in 'Disposed' State still use it.");
            }

            return result;
        }

        private List<ValidationResult> ValidateNotInUseWhenDeleted(List<AssetClass> assetClasses)
        {
            var results = assetClasses.Select(_ => new ValidationResult()).ToList();

            var identifiers = assetClasses
                .Select(ac => ac.Identifier)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .ToList();

            var assetClassIdsInUse = _entityLoader.GetAssetsByAssetClassIds(identifiers)
                .Where(asset => asset.AssetClassId != null && asset.AssetClassId.HasValue())
                .Select(asset => asset.AssetClassId.Identifier)
                .ToHashSet();

            for (int i = 0; i < assetClasses.Count; i++)
            {
                if (assetClasses[i].State == SlcAsset_Management.Behaviors.Asset_Class_Behavior.StatusesEnum.Active)
                {
                    results[i].AddFailReason(
                        AssetClassValidationHandler.AssetClassValidationField.State,
                        "Asset Class must not be in 'Active' State to Delete");
                }

                if (assetClassIdsInUse.Contains(assetClasses[i].Identifier))
                {
                    results[i].AddFailReason(
                        AssetClassValidationHandler.AssetClassValidationField.AssetClass,
                        "There are still Assets in this Asset Class. Please remove them first");
                }
            }

            return results;
        }

        #region Validation Methods

        private ValidationResult ValidateWithoutDatabaseAccess(AssetClass assetClass)
        {
            // DeviceTypeId format is critical - stop if invalid
            var criticalCheck = Validator<AssetClass>
                .Create(ValidateNonDbCriticalFields)
                .StopOnFailure();

            var standardChecks = Validator<AssetClass>
                .Create(ValidateManufacturerIsSet)
                .AndThen(ValidateDimensions)
                .AndThen(ValidatePowerConsumption)
                .AndThen(ValidateCollections)
                .AndThen(ValidateImages);

            return criticalCheck.AndThen(standardChecks).Validate(assetClass);
        }

        private ValidationResult ValidateNonDbCriticalFields(AssetClass assetClass)
        {
            var result = new ValidationResult();

            if (assetClass.ShouldValidate(assetClass.DeviceTypeIdField) && !AssetClassValidationHandler.IsAssetClassDeviceTypeValid(assetClass, out var deviceTypeResult))
            {
                result.AddFailuresFrom(deviceTypeResult);
            }

            if (assetClass.ShouldValidate(assetClass.NameField) && !AssetClassValidationHandler.IsAssetClassNameValid(assetClass, out var nameResult))
            {
                result.AddFailuresFrom(nameResult);
            }

            return result;
        }

        private ValidationResult ValidateManufacturerIsSet(AssetClass assetClass)
        {
            if (assetClass.ShouldValidate(assetClass.ManufacturerField)
                && !AssetClassValidationHandler.IsManufacturerSet(assetClass, out var manufacturerResult))
            {
                return manufacturerResult;
            }

            return new ValidationResult();
        }

        private bool ManufacturerExists(Guid manufacturerId)
        {
            return _peopleApi.Organizations.Count(OrganizationExposers.Id.Equal(manufacturerId)) > 0;
        }

        private static void AddManufacturerNotFound(ValidationResult result, Guid manufacturerId)
        {
            result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.Manufacturer,
                $"Referenced Manufacturer '{manufacturerId}' does not exist.");
        }

        private ValidationResult ValidateAgainstDeviceType(AssetClass assetClass, Dictionary<string, DeviceType> deviceTypeCache = null)
        {
            var result = new ValidationResult();

            if (!assetClass.DeviceTypeId.HasValue())
            {
                return result;
            }

            DeviceType deviceType;
            if (deviceTypeCache != null && deviceTypeCache.TryGetValue(assetClass.DeviceTypeId, out var cached))
            {
                deviceType = cached;
            }
            else
            {
                deviceType = _entityLoader.LoadDeviceType(assetClass.DeviceTypeId);
                if (deviceTypeCache != null)
                {
                    deviceTypeCache[assetClass.DeviceTypeId] = deviceType;
                }
            }

            if (deviceType == null)
            {
                result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.DeviceTypeId,
                    $"Device Type not found. Referenced Device Type '{assetClass.DeviceTypeId.Identifier}' does not exist.");
                return result;
            }

            if (deviceType.TagsInfo.Tags.Contains(SlcAsset_Management.Enums.TagOption.PowerProvider) && assetClass.PowerSupply == null)
            {
                result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.PowerSupply,
                    "Asset Class with 'Power Provider' Device Type must have a Power Supply.");
            }

            if (!AssetClassValidationHandler.IsHeightUnitValid(assetClass, deviceType, out var heightUResult))
            {
                result.AddFailuresFrom(heightUResult);
            }

            return result;

        }

        private ValidationResult ValidateReferencesAgainstDatabase(AssetClass assetClass)
            {
                var result = new ValidationResult();

                if (assetClass.ShouldValidate(assetClass.DeviceTypeIdField) && assetClass.DeviceTypeId.HasValue())
                {
                    var deviceType = _entityLoader.LoadDeviceType(assetClass.DeviceTypeId);
                    if (deviceType == null)
                    {
                        result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.DeviceTypeId,
                            $"Referenced Device Type '{assetClass.DeviceTypeId.Identifier}' does not exist.");
                    }
                }

                ValidateDataPortTypeReferences(assetClass.DataPorts, result);
                ValidatePowerPortTypeReferences(assetClass.PowerPorts,  result);

                return result;
            }

            private List<ValidationResult> ValidateBulkReferencesAgainstDatabase(List<AssetClass> assetClasses, Dictionary<string, DeviceType> deviceTypeMap)
            {
                var results = assetClasses.Select(_ => new ValidationResult()).ToList();

                // Existence is derived from the already-loaded device-type map (its keys are the
                // identifiers that actually exist), so no second device-type query is issued here.
                var existingDeviceTypeIds = deviceTypeMap.Keys.ToHashSet();

                var portTypeIds = assetClasses
                    .SelectMany(ac => (ac.DataPorts ?? new List<DataPortInfo>())
                        .Where(p => p?.PortType != null && p.PortType.HasValue())
                        .Select(p => p.PortType.Identifier)
                        .Concat((ac.PowerPorts ?? new List<PowerPortInfo>())
                            .Where(p => p?.PortType != null && p.PortType.HasValue())
                            .Select(p => p.PortType.Identifier)))
                    .Distinct()
                    .ToList();
                var existingPortTypeIds = _entityLoader.GetPortTypesByDomIds(portTypeIds).Select(pt => pt.Identifier).ToHashSet();

                var manufacturerExistence = assetClasses
                    .Where(ac => ac.ShouldValidate(ac.ManufacturerField) && ac.Manufacturer != null && ac.Manufacturer.HasValue())
                    .Select(ac => ac.Manufacturer.Identifier)
                    .Distinct()
                    .ToDictionary(id => id, ManufacturerExists);

                for (int i = 0; i < assetClasses.Count; i++)
                {
                    var assetClass = assetClasses[i];

                    if (assetClass.Manufacturer != null
                        && manufacturerExistence.TryGetValue(assetClass.Manufacturer.Identifier, out var manufacturerFound)
                        && !manufacturerFound)
                    {
                        AddManufacturerNotFound(results[i], assetClass.Manufacturer.Identifier);
                    }

                    ValidateDeviceTypeReference(assetClass, results[i], existingDeviceTypeIds);
                    ValidatePortTypeReferences(assetClass, results[i], existingPortTypeIds);
                }

                return results;
            }

            private static void ValidateDeviceTypeReference(AssetClass assetClass, ValidationResult result, HashSet<string> existingDeviceTypeIds)
            {
                if (assetClass.ShouldValidate(assetClass.DeviceTypeIdField)
                    && assetClass.DeviceTypeId != null
                    && assetClass.DeviceTypeId.HasValue()
                    && !existingDeviceTypeIds.Contains(assetClass.DeviceTypeId.Identifier))
                {
                    result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.DeviceTypeId,
                        $"Referenced Device Type '{assetClass.DeviceTypeId.Identifier}' does not exist.");
                }
            }

            private static void ValidatePortTypeReferences(AssetClass assetClass, ValidationResult result, HashSet<string> existingPortTypeIds)
            {
                
                foreach (var port in assetClass.DataPorts ?? new List<DataPortInfo>())
                {
                    if (port?.PortType != null && port.PortType.HasValue() && !existingPortTypeIds.Contains(port.PortType.Identifier))
                    {
                        result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.DataPortType, "DataPorts", $"Referenced Port Type '{port.PortType.Identifier}' does not exist.");
                    }
                }

                foreach (var port in assetClass.PowerPorts ?? new List<PowerPortInfo>())
                {
                    if (port?.PortType != null && port.PortType.HasValue() && !existingPortTypeIds.Contains(port.PortType.Identifier))
                    {
                        result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.PowerPortType, "PowerPorts", $"Referenced Port Type '{port.PortType.Identifier}' does not exist.");
                    }
                }
            }

            private void ValidateDataPortTypeReferences(IEnumerable<DataPortInfo> ports, ValidationResult result)
            {
                foreach (var port in ports ?? Enumerable.Empty<DataPortInfo>())
                {
                    if (port?.PortType == null || !port.PortType.HasValue())
                    {
                        continue;
                    }

                    var reference = port.PortType;
                    if (!_entityLoader.GetPortTypesByDomIds(new List<string> { reference.Identifier }).Any())
                    {
                        result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.DataPortType, "DataPorts", $"Referenced Port Type '{reference.Identifier}' does not exist.");
                    }
                }
            }

            private void ValidatePowerPortTypeReferences(IEnumerable<PowerPortInfo> ports, ValidationResult result)
            {
                foreach (var port in ports ?? Enumerable.Empty<PowerPortInfo>())
                {
                    if (port?.PortType == null || !port.PortType.HasValue())
                    {
                        continue;
                    }

                    var reference = port.PortType;
                    if (!_entityLoader.GetPortTypesByDomIds(new List<string> { reference.Identifier }).Any())
                    {
                        result.AddFailReason(AssetClassValidationHandler.AssetClassValidationField.PowerPortType, "PowerPorts", $"Referenced Port Type '{reference.Identifier}' does not exist.");
                    }
                }
            }

        private ValidationResult ValidateDimensions(AssetClass assetClass)
        {
            var validations = new List<ValidationResult>();

            if (assetClass.ShouldValidate(assetClass.DepthField)
                && !AssetClassValidationHandler.IsDepthValid(assetClass, out var depthResult))
                validations.Add(depthResult);

            if (assetClass.ShouldValidate(assetClass.WidthField)
                && !AssetClassValidationHandler.IsWidthValid(assetClass, out var widthResult))
                validations.Add(widthResult);

            if (assetClass.ShouldValidate(assetClass.HeightField)
                && !AssetClassValidationHandler.IsHeightValid(assetClass, out var heightResult))
                validations.Add(heightResult);

            if (assetClass.ShouldValidate(assetClass.HeightUField)
                && !AssetClassValidationHandler.ValidateHeightUnitBusinessRules(assetClass, out var heightUResult))
                validations.Add(heightUResult);

            if (assetClass.ShouldValidate(assetClass.WeightField)
                && !AssetClassValidationHandler.IsWeightValid(assetClass, out var weightResult))
                validations.Add(weightResult);

            return validations.MergeAll();
        }

        private ValidationResult ValidatePowerConsumption(AssetClass assetClass)
        {
            var validations = new List<ValidationResult>();

            if (assetClass.ShouldValidate(assetClass.TypicalPowerConsumptionField)
                && !AssetClassValidationHandler.IsTypicalPowerConsumptionValid(assetClass, out var typicalResult))
                validations.Add(typicalResult);

            if (assetClass.ShouldValidate(assetClass.MaximumPowerConsumptionField)
                && !AssetClassValidationHandler.IsMaxPowerConsumptionValid(assetClass, out var maxResult))
                validations.Add(maxResult);

            return validations.MergeAll();
        }

        private ValidationResult ValidateCollections(AssetClass assetClass)
        {
            var validations = new List<ValidationResult>();

            if (assetClass.ShouldValidate(assetClass.DataPortsField))
            {
                validations.Add(AssetClassValidationHandler.ValidateAssetClassDataPort(assetClass));
            }

            if (assetClass.ShouldValidate(assetClass.PowerPortsField))
            {
                validations.Add(AssetClassValidationHandler.ValidateAssetClassPowerPort(assetClass));
            }

            if (assetClass.ShouldValidate(assetClass.HoldersField))
            {
                validations.Add(AssetClassValidationHandler.ValidateAssetClassHolders(assetClass));
            }

            return validations.MergeAll();
        }

        private ValidationResult ValidateImages(AssetClass assetClass)
        {
            var validations = new List<ValidationResult>();

            if ((assetClass.ShouldValidate(assetClass.FrontImageField) || assetClass.ShouldValidate(assetClass.AttachmentsField))
                && !AssetClassValidationHandler.IsFrontImageInAttachments(assetClass, out var frontResult))
            {
                validations.Add(frontResult);
            }

            if ((assetClass.ShouldValidate(assetClass.BackImageField) || assetClass.ShouldValidate(assetClass.AttachmentsField))
                && !AssetClassValidationHandler.IsBackImageInAttachments(assetClass, out var backResult))
            {
                validations.Add(backResult);
            }

            return validations.MergeAll();
        }

        #endregion

        #region Helper Methods

        private bool IsNameInUse(string name, string exceptIdentifier = null)
        {
            return _entityLoader.CountAssetClassesByName(name, exceptIdentifier) > 0;
        }

        private List<ValidationResult> ValidateBulkNamesAgainstDatabase(List<AssetClass> assetClasses)
        {
            var results = assetClasses.Select(_ => new ValidationResult()).ToList();

            var uniqueNames = assetClasses
                .Select(a => a.Name)
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!uniqueNames.Any())
            {
                return results;
            }

            var batchIds = new HashSet<string>(
                assetClasses.Select(a => a.Identifier).Where(id => !string.IsNullOrWhiteSpace(id)));

            // Single bulk query via Tools.RetrieveBigOrFilter — no large AND filter
            var dbMatches = _entityLoader.GetAssetClassesByNames(uniqueNames);

            // External conflicts: DB records whose identifier is NOT in the current batch
            var externalConflictNames = dbMatches
                .Where(r => !batchIds.Contains(r.Identifier))
                .Select(r => r.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < assetClasses.Count; i++)
            {
                var name = assetClasses[i].Name;
                if (!string.IsNullOrWhiteSpace(name) && externalConflictNames.Contains(name))
                {
                    results[i].AddFailReason(
                        AssetClassValidationHandler.AssetClassValidationField.Name,
                        $"Asset Class Name '{name}' is already in use.");
                }
            }

            return results;
        }

        private static List<ValidationResult> ValidateNameDuplicatesInBatch(List<AssetClass> assetClasses)
        {
            var results = assetClasses.Select(_ => new ValidationResult()).ToList();

            var duplicateNames = assetClasses
                .Select((ac, idx) => new { ac.Name, Index = idx })
                .Where(x => !string.IsNullOrWhiteSpace(x.Name))
                .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1);

            foreach (var group in duplicateNames)
            {
                foreach (var item in group)
                {
                    results[item.Index].AddFailReason(
                        AssetClassValidationHandler.AssetClassValidationField.Name,
                        $"Asset Class Name '{item.Name}' is duplicated within the batch.");
                }
            }

            return results;
        }

        #endregion
    }
}