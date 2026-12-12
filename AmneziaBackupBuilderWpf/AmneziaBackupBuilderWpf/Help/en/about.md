📘 About the Program



**Amnesia User Helper** is a utility for preparing and editing

**split tunneling configurations** for **Amnezia VPN** on Windows.



The program is designed for situations

where only selected applications

should use the VPN connection,

while the rest of the system traffic

should go directly through the normal internet connection.



The main goal of the program is to simplify working with the

**Amnezia VPN backup configuration file (.backup)**

and make split tunneling configuration

more transparent and easier to manage.







## Why this program exists



The **Amnezia VPN client** already supports

**split tunneling**, but in practice it can be difficult to configure.



The configuration uses the **ExceptApps** list.



This means that applications

that are **not included** in this list

will go through the VPN.



As a result:



• it is difficult to understand which applications are involved in split tunneling



• managing a large number of executable files becomes inconvenient



• configuring the scenario

; **“only a few applications through VPN”**

; becomes complicated



**Amnesia User Helper**

allows working with this configuration

in a clearer and more convenient way.







## What the program does



The program works **only with the backup configuration file

of Amnezia VPN (.backup)** and allows you to:



• read the current split tunneling rules



• scan the system and find applications



• determine which programs should use the VPN



• generate a new configuration without manually editing files







⚠️ Important



The program **does not control the VPN connection**

and does not modify the behaviour of the

**Amnezia VPN client**.







## System scanning



The program can scan the system

and create a list of executable files (**EXE**).



This list is used as the basis

for building the split tunneling configuration.







💡 Note



Many applications consist of multiple executable files,

and some of them may independently perform network activity.







## Configuration validity



A split tunneling configuration

reflects the state of the system

at the moment it was created.



If after configuration:



• new programs are installed



• existing programs are updated



• directory structure changes



the configuration may no longer match the system.



In such cases it is recommended to:



• run the system scan again



• rebuild the configuration







## Network tools



The program also includes a helper section

called **Network Help**.



This section is designed to resolve

typical networking problems

that may occur while using VPN.



It contains tools for:



• restoring access to the local network when VPN is active



• restoring routing configuration



• fixing situations where the VPN adapter

; remains in an incorrect state after network interruption







⚠️ Important



The **Network Help** tools

do not modify the split tunneling configuration.

They are auxiliary utilities only.







## Important to understand



**Amnesia User Helper**

is a tool for analysing and configuring

split tunneling behaviour.



It helps explore how applications behave

and build a working configuration

for a specific system.



The program:



• does not modify system settings automatically



• does not control the VPN connection directly







## From the author



The program was created

as a practical tool for experimentation

and for finding working split tunneling configurations

in real-world environments.







---



© 2026 fagomson

