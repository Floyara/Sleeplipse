# Security

## Reporting a problem

Please do not open a public issue. On the **Security** tab of this repository choose **Report a vulnerability**. Only
the latest version gets fixes.

## What the app does to stay safe

- It runs with the rights of the current user and never asks for administrator rights.
- It does not use the network and accepts no commands from other programs. A second copy can only ask the first one to
  show its window.
- System libraries are loaded only from `System32`, and `shutdown.exe` is started by its full path. A file with the
  same name next to the exe or in the `PATH` is never used.
- Media covers come from other programs, so their size is limited and only bitmap formats are read.
- The settings are checked when they are read. Anything unreadable becomes the default.
- The Store package asks for two capabilities: `runFullTrust`, because an app in the sandbox cannot turn the PC off,
  and `globalMediaControl`, to see what is playing.

## The project

- The exe contains no third-party code. NuGet packages are only used to build and to test.
- The workflows use only official GitHub actions and get read access. The one job that prepares a draft release may
  write to the repository.
