✅ Recommended Solutions



This section contains examples

of practical usage scenarios

for **Amnesia User Helper**.



These configurations were tested

in real conditions

and can be used as a starting point

when configuring **split tunneling**.



⚠️ Important



Application behaviour may vary

depending on the program version

and system configuration.







## Edge through VPN



One of the most common scenarios

is to use VPN only for a browser.



For example:



• access websites through VPN  

• keep the rest of the system traffic direct







Configuration steps:



1. Load a backup  

2. Run system scan  

3. Click **Edge via VPN**.

4. Review the rows marked by the button. It finds `Edge` anywhere in the EXE name or path.







After that save a new backup

and restore it in **Amnezia VPN**.



In most cases

this is enough

for correct operation.







## Discord through VPN



Sometimes it is necessary

for only **Discord**

to use the VPN connection.



This can help

maintain a stable connection

to Discord servers.







Configuration steps:



1. Load a backup  

2. Run system scan  

3. Press the **Discord through VPN** button  

4. Mark the discovered EXE files







After saving the backup

and connecting to VPN



Discord will use the VPN tunnel

while the rest of the system

will use the normal connection.







## Edge + Discord through VPN



This scenario was also tested

and showed stable behaviour.







Configuration:



1. Load a backup  

2. Run system scan







Then:



3. Press **Edge through VPN**  

4. Clear the search field  

5. Press **Discord through VPN**  

6. Clear the search field again







After that save the backup

and load it in **Amnezia VPN**.







## Firefox through VPN



The **Firefox** browser

can also be configured

to work through VPN.



Use the button:



**Firefox through VPN**



The program will search

for all Firefox components

that may participate

in network activity.



After that

a split tunneling configuration

can be created.







## Yandex Browser through VPN



A similar scenario

can be used for **Yandex Browser**.



Use the button:



**Yandex through VPN**



The program will locate

the main browser components

in the system.



After that

you can configure

the browser to use VPN.







## Chrome and Opera

After scanning, click **Chrome via VPN** or **Opera via VPN**. The first button
marks rows containing `Google` in the EXE name or path. The second searches
for `Opera`. Review the matches and clear the marks on any other Google apps
you want to connect directly.

Browsers can use several executables, and results have varied across
configurations. Check the paths of the browser components, save the backup,
and restore it in Amnezia VPN. Fully exit the browser and connect to the VPN.
Reopen the browser and check its public IP.

## Experiments



**Amnesia User Helper**

is not a strict automatic tool.



It is closer to

a **configuration exploration tool**.



Some applications may require:



• adding several EXE files  

• removing unnecessary components  

• repeating the system scan







Sometimes the optimal configuration

appears only after

several experiments.







## If the configuration behaves unstable



If an application

does not work through VPN

as expected,

it is recommended to:



• run system scan again  

• check the list of EXE files  

• add missing components







Some applications use

multiple helper processes

that also participate

in network activity.



Adding those components

may improve stability.







## Main idea



**Split tunneling**

is a flexible mechanism.



It allows configuring

very different networking scenarios.



**Amnesia User Helper**

helps find a working configuration faster,

but sometimes

the best result

comes through experimentation.

