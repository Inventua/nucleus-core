## Load Balancing Extension
The Nucleus Load Balancing extension for Nucleus detects changes and co-ordinates cache removal operations across web servers.

### Overview
Nucleus caches most data entities in memory in order to improve performance. Modules and extensions can use the Nucleus Cache Manager to cache their 
own data. Without software support for load balancing in a load-balanced environment, when configuration or data is updated, only the web server which 
updated the data is aware of the change, and other web servers will use cached data from before the change occurred.

The Nucleus Load Balancing extension for Nucleus listens for cache clear and cache item removal events and sends notifications to the other web servers 
in a web farm so that they can remove edited data from their caches and refresh settings and content from the database. 

### Requirements

#### Shared database
Each web server must use the same database. You must use SQL server, MySQL or PostgreSQL. SQLite is not supported for access from mutliple servers.

#### Shared file systems
Each web server must use the same file system for file content. This requirement applies to the file system provider(s) used to store and retrieve files that 
are used by the web site or application. Web servers can (and should) use separate file systems for the Nucleus application and configuration files.

> **Recommended**: Use a shared [Azure Blob Storage](/other-extensions/azure-blob-storage/) or [Amazon S3](/other-extensions/amazon-s3/) file system.

#### Web Servers
Each node in the cluster (web server) must have a unique DNS name which can be used by the load balancing extension to send HTTP requests directly.
Web servers can run in any combination of Windows, Azure App Service or Linux.

#### Load balancer
You will need a hardware, software or other service to handle load balancing. Your load balancer will have a DNS name which is the public-facing name for
your web site or web application.



## Setup

Most users of the load balancing extension will already have a running instance of Nucleus and can skip this step, but if you are starting from scratch, set 
up your first web server as normal. Then, copy your configured Nucleus application folder to other web servers and test each server using its unique DNS name.



## Logging
Nucleus generates log files which include the server's local machine name. In Windows and Linux you can set the machine name during setup, or using operation 
system commands/tools, but in Azure App Service, the machine name is automatically generated.

> A future version of Nucleus will provide a way to override the machine name when it is used to generate log file names so that you can use a consistent 
name in Azure App Service.

## Scheduled Tasks


### Session affinity


### Nucleus core upgrades and module upgrades
