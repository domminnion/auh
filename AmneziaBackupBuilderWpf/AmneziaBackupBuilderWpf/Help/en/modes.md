🧩 Operating Modes



**Amnesia User Helper** supports two main operating modes.



They correspond to two typical tasks:



• creating a new split tunneling configuration  

• editing an existing configuration  



Understanding these modes helps

use the program more effectively.







## Mode 1 — Building a new configuration



This is the primary way

the program is used.



It is used when you want to create

**a new split tunneling configuration

from scratch**.



Typical workflow:



1. Load a backup from **Amnezia VPN**  

2. Run system scan  

3. Find the required applications  

4. Mark programs that should work **through VPN**  

5. Save a new backup  



After that the new backup can be

restored in the **Amnezia VPN client**.



This mode is used most often.







## System scanning



During scanning the program builds

a **master-list** —

a list of discovered EXE files.



This list is used for:



• searching applications  

• analysing configuration  

• building a new backup  







⚠️ Important



Windows does not provide

a simple method to determine

which programs use the network.



For this reason the program collects

**the largest possible list of EXE files**

to increase the chance that all

network-related components

of an application are found.







## Mode 2 — Editing an existing configuration



This mode is used when a configuration

already exists but needs adjustments.



For example:



• removing unnecessary applications  

• fixing a configuration mistake  

• adding one additional program  







In this case:



1. Load the existing backup  

2. Run system scan  

3. Compare the application list

;  with the configuration  



After that you can carefully

adjust the split tunneling rules.







## Viewing applications “Through VPN”



When the user marks

several applications,

a button appears

in the top panel:



**Show applications through VPN**



The button appears

when **more than five applications**

are selected.



This feature opens a separate window

showing the list of all selected EXE files.



This window helps verify

and edit the configuration.







Inside this window you can:



• view the selected files  

• quickly locate a specific EXE  

• remove individual elements

; from the configuration







This is useful if an unwanted

application was added accidentally.







## Selecting multiple rows



To make editing easier,

multiple rows can be selected.



This works using standard

Windows behaviour:



• **Shift** — select a range of rows  

• **Ctrl** — select individual items  



After selecting multiple rows,

their state can be changed together.







## Mass selection buttons



To speed up configuration,

two buttons are available:



• **Check all**  

• **Uncheck all**







These buttons allow quickly

changing the state

of a large list of applications.



This is useful during:



• mass editing  

• configuration experiments  

• testing different scenarios.







## Clear list



The **Clear list** button

clears the **master-list**

and scan results.



After that the application list

becomes empty.



This is different from **Reset**.







## Difference between Clear list and Reset



**Clear list**



• removes only scan results  

• the backup remains loaded  

• a new scan can be performed  







**Reset**



• returns the program

; to its initial state  

• unloads the current backup  

• clears all working data  







The **Reset** button

is used when you want

to start the configuration again.







## Important to remember



Split tunneling configuration

always depends on

the current state of the system.



If after configuration:



• new programs are installed  

• existing applications are updated  

• directory structure changes  







it is recommended to:



• run system scan again  

• rebuild the configuration.

