# Publishing in the Microsoft Store

The package is ready: `./build.ps1 -Msix` makes `artifacts/Sleeplipse.msix`. What is left can only be done by the owner
of the developer account.

## 1. Once: the account and the name

1. Register as an individual developer at [storedeveloper.microsoft.com](https://storedeveloper.microsoft.com). It is
   free and asks for a government-issued ID and a selfie. The **publisher display name** you choose there is public, so take one that you want
   everybody to see.
2. In [Partner Center](https://partner.microsoft.com/dashboard/apps-and-games/overview) choose **New product**, then
   **MSIX or PWA app**, and reserve the name *Sleeplipse*. If it is taken, reserve another one and change
   `DisplayName` in `packaging/AppxManifest.xml`.
3. Start a submission. When you reach the packages, open **Product management**, then **Product identity**. Copy three values into the *variables* of the GitHub
   repository (**Settings**, **Secrets and variables**, **Actions**, **Variables**). They are not secret, every
   package contains them.

   | Partner Center | Variable |
   | --- | --- |
   | `Package/Identity/Name` | `STORE_IDENTITY_NAME` |
   | `Package/Identity/Publisher` | `STORE_PUBLISHER` |
   | `Package/Properties/PublisherDisplayName` | `STORE_PUBLISHER_NAME` |

## 2. Test the package

Turn on the developer mode of Windows (search for "developer settings"), then:

```powershell
./build.ps1 -Register
```

Sleeplipse is in the Start menu now. Check at least these, because the automatic tests cannot:

- The PC really shuts down, sleeps and hibernates.
- The volume fades and comes back.
- A video in your browser and a song in your player are recognised.
- The popup on a second monitor and on a monitor with another scaling.

Then run the **Windows App Certification Kit** from the Windows SDK. The Store does the same checks.

## 3. Build the package for the Store

Either push a version tag (see [DEVELOPMENT.md](DEVELOPMENT.md#releasing-a-version)) and take the `.msix` from the
artifacts of the workflow run, or build it here:

```powershell
./build.ps1 -Msix -IdentityName "..." -Publisher "CN=..." -PublisherName "..."
```

The package is not signed, and that is right: the Store signs it. Every new submission needs a higher `Version` in
`Directory.Build.props`.

## 4. The submission

**Properties**

- Category: *Utilities & tools*.
- Does the product access, collect or transmit personal information? The app reads media titles but never saves or sends
  them, so *No*. The Store asks desktop apps for a **privacy policy** anyway: give the public address of
  [PRIVACY.md](../PRIVACY.md).
- Support: the address of the issues page.

**Age ratings:** a utility without content, purchases or communication.

**Packages:** upload the `.msix`. Only *Windows 10/11 Desktop* applies.

**Submission options:** the Store asks why the package needs the restricted capability `runFullTrust`:

> Sleeplipse is a Windows Forms desktop application. Its main function is to shut down, sleep or hibernate the PC at a
> chosen time, and to lower the system volume before that. These Windows functions are not available to apps in an
> AppContainer.

**Notes for certification**

> Press "15", then "Start" to run a timer. A warning appears one minute before the end. To see it at once, type 1 into
> the time field and press Enter. Attention: when the time is up, the PC really shuts down. "Sleep" can be chosen on the
> Settings page. The media functions need a video or a song playing, for example in a browser. No account is needed.

## 5. The listing

**Short description**

> A calm sleep timer. Turns your PC off at a time you pick, or when your film ends.

**Description**

> Start a film, set the moon and fall asleep. Sleeplipse turns your PC off for you.
>
> Pick a time by turning the hands of the clock, or let Sleeplipse wait until the film, the song or a few episodes
> are over. It sees what your browser or player tells Windows, waits when you pause and stops when you close it.
>
> In the last minutes the sunset makes the sound quieter and the screen darker, so nothing wakes you. A warning appears
> one minute before the end, in case you are still awake.
>
> No account, no ads, no internet connection. Note: "Shut down" closes programs without saving. "Sleep" and "Hibernate"
> keep them open.

**Features**

> - Turn off at a time, after some minutes, or when the media ends
> - Turn off after several episodes
> - Shut down, sleep or hibernate
> - Sound and screen fade gently
> - Small moon popup with OLED protection
> - Nine themes, light and dark
> - 18 languages

**Search terms:** sleep timer, shutdown timer, auto shutdown, turn off PC, sleep, bedtime, hibernate

**Screenshots:** six pictures, 1920 × 1080, in [docs/images/store](images/store). They show the real app on Windows;
retake them when the look changes.

## Links

- [Free registration for individual developers](https://learn.microsoft.com/en-us/windows/apps/publish/whats-new-individual-developer)
- [Checklist before the submission](https://learn.microsoft.com/en-us/windows/apps/publish/store-readiness-checklist)
- [Store policies](https://learn.microsoft.com/en-us/windows/apps/publish/store-policies)
- [Screenshots and images](https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/screenshots-and-images)
- [App capabilities](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/app-capability-declarations)
