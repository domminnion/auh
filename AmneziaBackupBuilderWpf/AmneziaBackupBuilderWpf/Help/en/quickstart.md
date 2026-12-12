⚡ Quick Start

This section describes the basic workflow for using
**Amnesia User Helper** to configure split tunneling
in **Amnezia VPN** on Windows.



## Mandatory requirement: run as administrator

⚠️ Important  
**Amnesia User Helper must be run with administrator privileges.**

Without administrator rights, the application will not work correctly.

In this case:

• system scanning will be incomplete;

• some executable files will not appear in the list;

• features in the **"Network Help"** section will not work.

Therefore, always run the application **as administrator**.



## Before you start

Before using the application, make sure that:

• **Amnezia VPN is installed** on your system;

• the VPN connection is configured and working;

• you can connect to the server using the **Amnezia VPN** client.

⚠️ Important  
**Amnesia User Helper does not control the VPN connection.**  
It only works with the backup configuration file.



## Step 1. Save a backup in Amnezia VPN

In the **Amnezia VPN** client:

1. Open the connection settings.  
2. Use the **Save Backup configuration** function.  
3. Save the file with the **.backup** extension.

This file will be used for further work
in **Amnesia User Helper**.



## Step 2. Load the backup into the application

1. Launch **Amnesia User Helper**.  
2. Click the **"Load backup"** button.  
3. Select the `.backup` file.

The application accepts only valid
**Amnezia VPN** backup files.

If an invalid file is selected,
the application will reject it
and display an error message.

After successful loading, the **"Load backup"**
button changes to **"Replace backup"**.



## Step 3. Scan the system

After loading the backup, you need to obtain
a list of executable files in the system.

To do this:

1. Click the **"Scan"** button.  
2. The application will search for EXE files.  
3. A list of system applications will be created.

⚠️ Important  
The backup itself **does not contain a list of system applications**.

The list appears only after scanning
or loading a master list.

Scanning creates a **snapshot of the system state**
at the moment the operation is performed.



## Step 4. Find the required applications

Enter part of an EXE name or path in the search box. For example, entering
`Edge` shows every row containing that word in the file name or path.

## Quick search buttons

**Edge via VPN**, **Discord via VPN**, **Firefox via VPN**, **Yandex via VPN**,
**Chrome via VPN**, and **Opera via VPN** fill in the search box and mark
matching selectable rows as **Via VPN**. Other apps keep their existing marks.

**Edge via VPN** marks every selectable row whose EXE name or full path
contains `Edge`, regardless of case.

**Chrome via VPN** searches for `Google` in the EXE name or path. This finds
`chrome.exe` in the Google installation folder. Review the matches because
other Google apps may also be marked. **Opera via VPN** searches for `Opera`
in the same way. If the browser is in a custom folder and the preset misses
its EXE, find it by name and mark it manually.

The author tested the Edge, Discord, Firefox, and Yandex presets with other
traffic routed directly.

## Example of quick setup

For example, you can quickly configure:

**Edge and Discord via VPN, all other traffic directly.**

Steps:

1. Load the backup.  
2. Scan the system.  
3. Click **Edge via VPN**.  
4. Clear the search field.  
5. Click **Discord via VPN**.  
6. Clear the search field again.

After that, the required files will be found
and added to the configuration.

Then save the new backup
and load it into **Amnezia VPN**.



## Step 5. Mark applications as "Via VPN"

Mark the **"Via VPN"** checkbox for applications
that should use the VPN.

⚠️ Important  
The configuration uses the **ExceptApps** list.

This means:

• applications **not present** in ExceptApps
work through VPN;

• applications **present** in ExceptApps
work directly.

Therefore, in scenarios like
**"only one application via VPN"**
the exception list can be very large.

This is normal behavior.

### Example: Firefox goes directly, other apps use the VPN

1. In AUH, load the original Amnezia VPN `.backup` with no app exclusions and run a scan.
2. If anything is already marked, click **Clear marks**. Then click **Firefox via VPN** to mark the Firefox files found by the scan.
3. Click **Reverse marks** and check that only the intended Firefox executables are left unmarked.
4. Click **Save backup**. Restore the file in Amnezia VPN as described in step 7.

Reversing marks affects every selectable row, including those hidden by search.
The checkboxes for protected Windows files stay locked.

After connecting to the VPN, reopen Firefox and Edge. On the same public IP
checker, Firefox should show your usual public IP and Edge should show the VPN IP.

## Step 6. Save the new configuration

Click the **"Save backup"** button
and save the new `.backup` file.

The application will generate
a new split tunneling configuration.



### Windows DNS and File Explorer protection

When saving a working backup, AUH keeps four files from the installed copy
of Windows out of the VPN bypass list:

- `%SystemRoot%\System32\svchost.exe` hosts the DNS Client service. The service can inherit VPN bypass from `%SystemRoot%\System32\services.exe` and `%SystemRoot%\System32\wininit.exe`, so AUH protects all three paths.
- `%SystemRoot%\explorer.exe` is File Explorer. An app launched from File Explorer can inherit its VPN bypass.

Protection matches the full path. The checkboxes for these files are locked
in the left column. The right column shows the rules in the loaded backup.
If it already lists a protected path, AUH removes it from the bypass list
when you save the working backup, including when you build one from a template.
The source template and the computer's DNS settings are preserved.

## Step 7. Restore the backup in Amnezia VPN

In the **Amnezia VPN** client:

1. Disconnect the VPN if it is connected.
2. Select **Restore from backup** and open the generated `.backup` file.
3. Save your work and fully exit the apps whose routing is changing.
4. Connect to the VPN, then reopen the apps and check their public IP addresses.

## If Edge is still using its previous route

Closing the browser window may not be enough: Edge can keep running in the
background. Before testing again, open Task Manager (`Ctrl+Shift+Esc`), go to
**Details**, and check that no `msedge.exe` processes remain.

To avoid checking for leftover processes every time, open
`edge://settings/system/manageSystem` in Edge and turn off **Startup boost**
and the option to keep background extensions and apps running after Edge closes,
if those settings are available.

## If Amnezia itself does not connect

Quit Amnezia using its icon in the notification area near the clock, open a
single instance of the client, and try connecting again. If that does not work,
restarting Windows remains a fallback. If the problem recurs, enable logging
under **Settings → Application → Logging** before the next test to help identify
why the tunnel does not come up.



## About Kill Switch

The **Amnezia VPN** client may include
a **Kill Switch** feature.

It blocks traffic outside the VPN
while the connection is active.

However, when using split tunneling,
this feature may interfere with
local services.

For example:

• media servers;  
• local FTP servers;  
• SSH connections;  
• other services within the local network.

Therefore, when using split tunneling,
it is often recommended to **disable Kill Switch**
in **Amnezia VPN** settings.



## If the configuration stops working

Split tunneling configuration reflects
the system state at the time it was created.

If applications were installed or removed
after configuration, it is recommended to:

• run the scan again;  
• rebuild the configuration.



## Button locking

Some buttons may become temporarily unavailable.

This is done to prevent errors
and loss of changes.

For example:

• if no backup is loaded —
the **"Scan"** button is disabled;

• during scanning,
you cannot load another backup;

• if changes have been made,
replacing the backup may be temporarily unavailable.



## "Reset" button

The **"Reset"** button returns the application
to its initial state.

It clears the current working data
and allows you to start over.

In practice, **"Reset"** means
**start from scratch**.



## If network issues occur

If network problems appear after using VPN,
use the **"Network Help"** section.

It provides tools for:

• restoring local network access;

• restoring routing;

• fixing VPN tunnel adapter issues.
