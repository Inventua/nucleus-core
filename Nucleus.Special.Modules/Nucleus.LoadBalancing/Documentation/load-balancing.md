## Load Balancing Extension
The **Load Balancing Extension for Nucleus** monitors changes to module settings and content, and ensures cache consistency across all web servers in a 
load-balanced environment by broadcasting update notifications to each node in the web farm.

> The Nucleus Load Balancing extension requires Nucleus 3.0.0.4 or later.

### Overview
Nucleus caches most data entities in memory to enhance performance, and modules and other extensions can leverage the [Nucleus Caching System](/developers/caching-data) 
to store their own data in the cache. In a load-balanced environment, updates to configuration and data are only recognized by the server that made 
the change—other web servers may continue using outdated cached data.

The Nucleus Load Balancing Extension addresses this issue by listening for cache clear and cache item removal events, which are called when data is 
changed. It then sends notifications to other web servers in the web farm, instructing them to invalidate the affected cache entries and reload 
updated settings and content from the database.

### Requirements

#### Shared database
All web servers must use the same (shared) database. Use SQL server, MySQL or PostgreSQL. SQLite can work but the other database providers are usually 
a better choice for most production systems because only a single transaction can write to the database at one time.

#### Shared file system
The file system used for your site or application's content is separate from the file system used for the application files (installation).

**Site Content**: All nodes (web servers) must use the same shared file system for files which are part of your site or application's content.  
**Application Installation**: Web servers can (and should) use separate file systems for the Nucleus application and configuration files. This avoids 
problems with locked files when upgrading Nucleus or extensions.

> **Recommended**: Use a [Azure Blob Storage](/other-extensions/azure-blob-storage/) or [Amazon S3](/other-extensions/amazon-s3/) file system.

#### ASP.NET Core Data Protection
In a load-balanced environment, data protection keys must be shared between nodes. When installed, the load balancing extension stores data protection 
keys in a database table. This is automatic and no configuration is required.

#### Web Servers
Each node in the cluster (web server) must have a unique DNS name which can be used by the load balancing extension to send HTTP requests to them.
Each node can run in (any combination of) Windows, Azure App Service or Linux.

> You may want to configure your firewall, load balancer, or other relevant services to restrict public access to the unique DNS names. Ensure that all 
nodes can still communicate with each other using these DNS names, and that your operations or administrative users can access them as well.

#### Load balancer
You will need a hardware, software or cloud-based service to handle load balancing. Your load balancer will have a DNS name which is the public-facing name for
your web site or web application.

See Also:  

| Software                         | Cloud Services                                                 |
|----------------------------------|--------------------------------------------------------------------------------------|
| [NGINX Load Balancing](https://docs.nginx.com/nginx/admin-guide/load-balancer/http-load-balancer/)   | [Azure Load Balancer](https://learn.microsoft.com/en-us/azure/load-balancer/load-balancer-overview)   | 
| [Apache Load Balancing](https://docs.redhat.com/en/documentation/red_hat_jboss_web_server/3/html/http_connectors_and_load_balancing_guide/sect-configure_load_balancing_using_apache_http_server_and_mod_jk)  | [AWS Load Balancing](https://aws.amazon.com/elasticloadbalancing/)   | 

Note: These are just some examples of load balancing software and services - there are many more options.


### Setup
1. Most users of the load balancing extension will already have a running instance of Nucleus and can skip this step, but if you are starting from scratch, set 
up your first web server as normal. Then, copy your configured Nucleus application folder to other web servers and test each server using its unique DNS name.
2. Install the load balancing extension on each node.
3. Log in as a super-user and click `Settings` in the control panel on the left. Then click `Load Balancing`.
4. In the load balancing settings page, enter the web address for each web server, including the scheme (http or https), the unique DNS name for the node and
the port, if required. You can enter a description for reference, and you must select 'create' or select an existing API key. If you create API keys manually, 
add 'load-balancing' to the API key scope. 
5. After you add your web servers you will need to restart Nucleus on each node (web server) so that they read the new list of servers and start sending 
notifications.

### Load Balancer Settings

#### Session Affinity
Most load balancers will have settings to enable 'Session Affinity'. When enabled, Session Affinity sends requests from a particular end user to the 
same web server.

Session Affinity is not *required*, but is *recommended* because it can improve performance because it increases the likelihood that a users's 
session information is already cached on the web server that services their request. It can also help when editing content - Even though cache 
event notifications are sent immediately, it is possible for the  to arrive *after* a request to display content, so that you are served the 
"old" content. Session Affinity avoids this possibility because the web server that updated the content is the same server that returns it.

#### SSL Offloading
Some load balancers can terminate the SSL tunnel at the load balancer. A convention is that the load balancer will add a `X-Forwarded-Proto` header to 
identify the originating scheme, and may also add `X-Forwarded-For`, `X-Forwarded-Host` and `X-Forwarded-Prefix` headers. Nucleus has a configurable option 
to enable the use of load balancing headers: `Nucleus:ForwardedHeaders:Enabled`, which is enabled by default.

See Also: [Configuration Reference](/configuration-reference#nucleus)


### Other Settings

#### Logging
Nucleus generates log files which include the server's local machine name. In Windows and Linux you can set the machine name during setup, or using operation 
system commands/tools, but in Azure App Service, the machine name is automatically generated.

> By default, log files are written to the `Logs` folder in the path specified in the appSettings.[environment].json Nucleus:FolderOptions:DataFolder 
setting, which refers to a local machine folder - so you can only view log files which belong to the current server (node). If you want to be able to view logs 
for all nodes from any server, you can configure Nucleus to store logs in a shared location. Override the folder location used for logs by adding or updating the 
Nucleus:TextFileLoggerOptions:Path setting. 

    "TextFileLoggerOptions": {
      "Path": "smb://my-san/nucleus/logs",
      "LogFileRetention": "14.00:00:00"
    }

> If you specify a Windows-style UNC path like `\\my-san\nucleus\logs`, remember to double up the `\` characters - like `\\\\my-san\\nucleus\\logs` - because `\` 
is a reserved character in JSON.

See Also: [Configuration Reference](/configuration-reference#nucleustextfileloggeroptions)

> In Nucleus version 3.0.0.5 and later, you can override the name used to identify the server in logging filenames, for scheduled task history and in 
observability/instrumentation. Refer to the MachineName setting in the [Configuration Reference](/configuration-reference#nucleus).

#### Scheduled Tasks
Scheduled tasks can be configured to run 'Per Server' or 'Per Instance'. 

**Per Server** tasks run on all servers. Tasks which deal with managing server-specific data like the 'Collect Cache' task are configured to run 'Per-Server'.  
**Per Instance** tasks may run on any server, but their schedule is co-ordinated across servers and they won't run on more than one server at a time. 
Per-Instance tasks generally perform tasks which check and update the database, or are long-running processes like a search feed. 

In a single-server setup, it doesn't make a difference whether tasks run 'Per Server' or 'Per Instance' but when you have multiple nodes, it can be 
important. For tasks that run quickly, like 'Remove Expired Sessions', it's fine to run on all servers - the ones that you need to 
review carefully are resource intensive or long-running tasks, like 'Search Feed'. You should review your scheduled tasks and choose 
the appropriate setting for each one. 

#### Core and module upgrades
Each node *should* run the same version of Nucleus, and of any installed extensions. The load balancing extension does not co-ordinate extension installation 
or upgrades. When you upgrade (or install) an extension, you will need to access each web server (node) using its unique DNS address and install 
the extension. When you upgrade the Nucleus application, you will need to perform the upgrade process on each node.