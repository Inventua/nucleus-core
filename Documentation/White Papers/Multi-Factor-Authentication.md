# Multi-Factor Authentication in Nucleus 

## Introduction
Multi-Factor Authentication grants access to a web site or application after presenting two or more types of evidence of a user's claim to 
their identity. This contrasts with simple user name/password authentication, where only the password is used as evidence of the user identity.

Nucleus introduced multi-factor authentication (MFA) in version 3.1, with an extensible MFA framework, a TOTP Autheticator App provider, and an email
provider.

## Setup
By default, multi-factor authentication is not enabled. To enable it, log on as a system administrator or site administrator, then click the 'Manage' 
icon and select "Multi-Factor Authentication Settings".

Your site's multi-factor authentication policy can be set to:

{.table-25-75}
|                                  |                                                                                            |
|----------------------------------|--------------------------------------------------------------------------------------------|
| Disabled                         | Multi-factor authentication is not available. This is the default.                         |
| Enabled                          | Multi-factor authentication is available, users have the option to configure it. Users must configure any providers which are set to "enforced" (see below). }
| Required                         | Multi-factor authentication is available, users MUST configure at least one MFA provider.  |

Each installed multi-factor authentication provider is displayed, and can be enabled/disabled, and enforced. Click the edit button on the right-hand side
of the list to edit settings.

{.table-25-75}
|                                  |                                                                                            |
|----------------------------------|--------------------------------------------------------------------------------------------|
| Disabled                         | The provider is not available.                                                             |
| Enabled                          | The provider is available.                                                                 |
| Enforced                         | The provider is available and users must configure it.                                     |

All providers have the "Enable Multifactor Authentication Provider" and "Enforce Multifactor Authentication Provider" settings, and 
specific providers have their own settings.

### Site Administrators
Site Administrators are treated the same as other users for the purpose of allowing and enforcing use of multi-factor authentication.

### System Administrators
Multi-factor authentication cannot be set up for system administrators.


## Emergency Disable
If you need to temporarily disable multi-factor authentication, you can add a Nucleus:DisableMultifactorAuthentication setting in your 
`appSettings.json` or `appSettings.Production.json` configuration file.

```
 "Nucleus": {
   "DisableMultifactorAuthentication": true    
 }
```

For more information on configuration files, refer to [Configuration Reference](https://www.nucleus-cms.com/configuration-reference/)