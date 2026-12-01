# Multi-Factor Authentication in Nucleus 

## Introduction
Multi-Factor Authentication grants access to a web site or application after presenting two or more types of evidence of a user's claim to 
their identity. This contrasts with simple user name/password authentication, where only the password is used as evidence of the user identity.

Nucleus introduced multi-factor authentication (MFA) in version 3.1, with an extensible MFA framework, a TOTP Authenticator App provider, and an email
provider.

## Setup
By default, multi-factor authentication is not enabled. To enable it, log on as a system administrator or site administrator, then click the 'Manage' 
icon and select "Multi-Factor Authentication Settings".

![Multi-Factor Authentication](Multi-Factor-Authentication.png)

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

The email MFA provider sends an email using a mail template, so you must set up and select a mail template.

### Example Mail Template
{.table-25-75}
|                                  |                                                                                            |
|----------------------------------|--------------------------------------------------------------------------------------------|
| Email Type                       | Email Multi-factor Authentication                                                          |
| Subject                          | Multi-factor Authentication for @Model.Site.Name                                           |
| Body                             | See below                                                                                  |

```
@Model.User.UserName,
<p>
  You are receiving this email because you have configured multi-factor authentication using this address at <a href="@Model.Site.AbsoluteUrl(true)">@Model.Site.Name</a>, and a sign-in is in progress.
</p>
<p>
  Your sign in code is <strong>@Model.OneTimePassword</strong>
</p>
Use this code to complete your sign in. If this wasn't you, please change your password.
```

### User Configuration
Users configure Multi-factor Authentication in the "Account Settings" (user profile) page.

If the site's MFA policy is "Required", users must configure at least one provider. Also, users must configure all providers that are set 
to "enforced. 

The setup process generally consists of entering or selecting required values for the provider, then generating a challenge using a 
method that is specific to each MFA provider, and then entering the challenge response to verify that the challenge data was received 
or generated correctly.

For example, for the email MFA provider, the user enters an email address, and an email containing a one-time code is generated and 
sent. The user must read the email and copy the one-time code to verify that they own and can access  the specified email address.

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

For more information on configuration files, refer to the [Configuration Reference](https://www.nucleus-cms.com/configuration-reference/) page.