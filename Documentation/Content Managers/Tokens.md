## Token Replacement
Nucleus Modules can use the Nucleus token replacement system to dynamically replace tokens with values when the module 
is rendered. Token replacement is available in the Text/Html, Static Content, Multi-Content and Accept Terms modules. Tokens
can be used with all content types, including plain text, HTML, and Markdown. 

Token replacement must be enabled in the module settings page for each module that uses them.

> The Token replacement system in Nucleus can be extended by Nucleus extensions which implement the ```ITokenReplacement``` interface. 

Tokens are replaced at run time with their generated value. 

When edit mode is on, tokens are displayed in raw form (values are not replaced).

Tokens are specified in the form:

```[token,format,default]```, where:
- **token**: Is the name of the token.
- **format**: Is an optional format string to apply to the token value. This is used for formatting dates, numbers and strings. The format 
is specified in the form described by [How to format numbers, dates, enums, and other types in .NET](https://learn.microsoft.com/en-us/dotnet/standard/base-types/formatting-types). 
To specify a format with a comma in it, use the escape chacter '\\' before the comma. The format value is optional. If you do not want to specify 
a format, but you do want to specify a defaukt value, you can specify the format as an empty string - ```[my-token,,my-default]```.
- **default**: Is an optional default value to use if the token cannot be replaced. This is useful for providing a fallback value if the 
token is not available in the current context. The literal value 'null' can be used to indicate that no default value should be used, and 
the token will be replaced with an empty string if it cannot be resolved.

### Examples:

`[DateTime]` the current date and time in the user's time zone, formatted as a string using the default format for dates and times. 
`[DateTime,yyyy-MM-dd]` the current date in the format `yyyy-MM-dd`. 
`[DateTime,dddd]` the day of the week. 
`[Site.Name]` the name of the site. 
`[User.Name,,Anonymous]` the logged-on user's name, or "Anonymous" if the user is not logged on. 
`[User.Name,Hello {0}\,,null]` the logged-on user's name, formatted as "Hello {UserName}", or an empty string if no user is logged on. 

The Nucleus core implements a token replacer which supports the following tokens:

{.table-25-75}
| Token                           | Value                                                                                      |
|---------------------------------|--------------------------------------------------------------------------------------|
| DateTime                        | The current date and time, converted to the user's time zone. |
| DateTime.UTC                    | The current date and time, in UTC. |
| DateTime.Server                 | The current server date and time, using the time zone that is configured on the server. |
| Site.Name                       | The site's name. |
| Site.Alias                      | The site's default alias (site Url with no scheme). |
| Site.Url                        | The absolute Url of the site including the scheme (http/https) of the current request and the site's default alias . |
| Page.Name                       | The current page's name. |
| Page.Description                | The current page's description. |
| Page.Keywords                   | The current page's keywords. |
| Page.Url                        | The current page's absolute Url. Derived using the default route for the page and the the scheme (http/https) of the current request. |
| Page.RelativeUrl                | The current page's relative Url. Derived using the default route for the page. |
| Page.Title                      | The current page's title. |
| Page.DateAdded                  | The current page's creation date and time. |
| Page.DateChanged                | The current page's updated date and time. |
| Page.DateUpdated                | The current page's updated date and time, or if null, the creation date and time. |
| User.Name                       | The logged-on user name. |
| Connection.RemoteIpAddress      | The IP address of the machine which sent the HTTP request. |
| Connection.RemoteIpAddress.IPV4 | The IP address of the machine which sent the HTTP request, converted to IPV4. |
| Connection.RemoteIpAddress.IPV6 | The IP address of the machine which sent the HTTP request, converted to IPV6. |