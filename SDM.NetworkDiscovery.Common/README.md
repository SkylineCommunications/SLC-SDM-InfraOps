# Skyline.DataMiner.SDM.NetworkDiscovery.Common

## About

SDM models and repositories for the InfraOps `(infraops)network_discovery` DOM module:

- `DiscoveryScan`: one network discovery scan (range, ports, state, progress counters, resume cursor).
- `DiscoveredDevice`: one host found by a scan (identity and review state).

Use `NetworkDiscoveryApiHelper` to get the validated repositories. The extension methods in
`Skyline.DataMiner.SDM.NetworkDiscovery.Extensions` give bounded store operations, for example
`GetActive()`, `GetLatest(max)`, `Count(scanId, reviewState)`, `SaveMany(devices)` and `UpdateMany(devices)`.

The module JSON (DOM definitions) is owned by the InfraOps solution, not by this package.

### About DataMiner

DataMiner is a transformational platform that provides vendor-independent control and monitoring of devices and services. Out of the box and by design, it addresses key challenges such as security, complexity, multi-cloud, and much more. It has a pronounced open architecture and powerful capabilities enabling users to evolve easily and continuously.

The foundation of DataMiner is its powerful and versatile data acquisition and control layer. With DataMiner, there are no restrictions to what data users can access. Data sources may reside on premises, in the cloud, or in a hybrid setup.

A unique catalog of 7000+ connectors already exists. In addition, you can leverage DataMiner Development Packages to build your own connectors (also known as "protocols" or "drivers").

> **Note**
> See also: [About DataMiner](https://aka.dataminer.services/about-dataminer).

### About Skyline Communications

At Skyline Communications, we deal in world-class solutions that are deployed by leading companies around the globe. Check out [our proven track record](https://aka.dataminer.services/about-skyline) and see how we make our customers' lives easier by empowering them to take their operations to the next level.
