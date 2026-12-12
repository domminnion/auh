❓ FAQ



This section contains answers

to the most common questions

that may arise

when working with **Amnesia User Helper**.







## Why does the program show so many EXE files?



Windows does not provide

a simple way to determine

which programs actually use

network connections.



Many applications consist

of multiple executable files,

and some of them

may perform network activity.



Because of this,

the program builds

**the most complete possible list

of EXE files**

to increase the chance

that all components

of an application are detected.



This is normal behaviour.







## Why do some programs appear that do not use the internet?



The system scan creates

a **master-list** —

a general list of discovered EXE files.



This list may include:



• system components  

• helper processes  

• programs without network activity  



This is intentional.



It is better to include extra items

than to miss an important component

of an application.







## Why is the list so large after scanning?



Modern Windows systems

may contain hundreds

or even thousands

of executable files.



This is especially noticeable

on systems with many installed programs.



To make navigation easier,

the program provides:



• a search field  

• quick application search buttons  



These tools help quickly locate

the required entries.







## Why does an empty backup show many applications?



In **Amnezia VPN configuration**

the list **ExceptApps**

is used.



With per-app split tunneling enabled in Windows exclusion mode, the list sets
the following rules.



• applications **in ExceptApps**

use the **direct connection**



• applications **not in ExceptApps**

use the **VPN connection**



Therefore,

if the **ExceptApps list is empty**,

it means that:



**no applications are excluded by this rule.**



When such a backup is loaded

in **Amnesia User Helper**

and a system scan is performed,

the program shows applications

and whether each appears in the exception list.



This is normal behaviour.







## Why does the configuration sometimes need rebuilding?



A split tunneling configuration

reflects the state of the system

at the moment it was created.



If later:



• new programs are installed  

• existing applications are updated  

• directory structures change  



the configuration may

no longer match the system.



In such cases it is recommended to:



• run the system scan again  

• rebuild the backup.

Executables the scan missed may remain outside the exception list and use the VPN.


## How do I check why an exception did not work?

AUH writes the exception list to the `.backup` file. After you restore it,
the Amnezia VPN client for Windows applies the rules.

1. Export a `.backup` from Amnezia VPN on Windows and keep the original file.
2. Add one test executable to the client’s exceptions manually. With the VPN connected, compare its public IP with the IP seen by an app that is not excluded.
3. Restore the backup AUH prepared from the original file. Check the client’s exceptions and repeat the test with the same client version, server, and protocol.

Record the Kill Switch setting and keep it the same in both tests. If the manual
exception works but the imported one does not, compare the rules in the client.
If the manual exception has no effect, first check split tunneling in that
client configuration.

Before testing exceptions, make sure both apps can reach the same endpoint
without the VPN and through the full tunnel. If the endpoint is unreachable,
use a different one.

With an inverted list, how the app is launched matters. The
[Windows driver](https://github.com/mullvad/win-split-tunnel/blob/v1.2.5.0/README.md#process-management)
can propagate an exclusion to child processes. AUH keeps File Explorer
(`%SystemRoot%\explorer.exe`) out of the bypass list when it saves a working
backup. If you start Edge from PowerShell and PowerShell is on the bypass list,
Edge may still inherit its route. Fully exit the browser, reopen it the way you
normally would, and check its public IP.







## Why do some applications work through VPN unreliably?



Some programs use

a complex architecture

consisting of several processes.



For example:



• main process  

• networking components  

• helper services  



If one of those processes

is not included

in the configuration,

part of the network traffic

may go directly.



In this case it is recommended to:



• run system scan again  

• verify all EXE files of the application  

• add missing components.







## How can I check the route used by Chrome or Opera?

**Chrome via VPN** marks EXE names and paths containing `Google`.
**Opera via VPN** marks those containing `Opera`. Review the marked paths, including any
browser helpers that use the network. The Chrome preset can also match other
Google apps.

Results have varied across configurations. After restoring the backup in
Amnezia VPN, fully exit the browser and reopen it once the VPN is connected.
Check the public IP in the browser you are testing.

## What does the “Clear list” button do?



The **Clear list** button

removes scan results

and clears the **master-list**.



After that the application list

becomes empty.



The loaded backup

remains unchanged,

and a new scan

can be performed.







## What is the difference between “Clear list” and “Reset”?



**Clear list**



• removes only scan results  

• the backup remains loaded  

• you can run a new scan  







**Reset**



• returns the program

to its initial state  

• unloads the current backup  

• clears all working data  







## Why are some buttons disabled?



The program uses

a button locking system

to prevent configuration errors.



For example:



• if a backup is not loaded,

scanning cannot start



• during scanning

another backup cannot be loaded



• while editing configuration

some actions may be temporarily unavailable



This protects the current

configuration state.







## What is Kill Switch?



**Kill Switch**

is a feature

of the **Amnezia VPN client**.



It blocks network traffic

if the VPN connection drops.



This increases security,

but when using

**split tunneling**

it may cause issues.







## Why can Kill Switch interfere?



When **Kill Switch**

is enabled,

some local connections

may stop working.



For example:



• local media servers  

• FTP servers  

• SSH connections  

• devices in the local network  







Keep the Kill Switch setting unchanged during the initial split tunneling test
so that the manual and imported rules are tested under the same conditions.







## Does AUH change Windows network settings?



Preparing a `.backup` changes only that file. Separate network help actions
can change Windows network interface settings when you run them.







## If something goes wrong



If after changing the configuration

VPN behaves incorrectly:



1. restore the previous backup

in **Amnezia VPN**



or



2. rebuild the configuration

using **Amnesia User Helper**



This is the safest way

to restore a working state.

