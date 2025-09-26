## Data Viewer Module
The Data Viewer module retrieves data from a database, Http request or file and displays it in a 
table or tile layout. Source data from Http requests and files can be in Json, XML, CSV or Excel format. 

You can control which columns are displayed, their headings, alignment and format.

![Data Viewer](data-viewer.png)

### Settings

![Data Viewer Settings](data-viewer-datasource.png)

{.table-25-75}
| General Settings     |                                                                                      |
|----------------------|--------------------------------------------------------------------------------------|
| Data Source Type     | Web Api, Database or File. |

#### Web Api Data Source
The Web Api data source retrieves data using a Http request.

{.table-25-75}
| Web Api Settings     |                                                                                      |
|----------------------|--------------------------------------------------------------------------------------|
| EndPoint             | The endpoint (Url) to request data from. |
| Http Method          | The Http method to use. Only GET is supported. |
| Path                 | See below. |


> **Caching**  
The WebApi data provider caches results (in a cached named `DataViewerResultsCache`). If the cache options for DataViewerResultsCache are not 
configured in your [application settings](https://www.nucleus-cms.com/configuration-reference/#nucleuscacheoptions), the default cache expiry 
time is 15 minutes. The cache key includes parameter names and values, so if you use parameters whose values are derived 
from tokens or HTTP request values, the cache will contain separate entries for each unique set of parameter values.


#### Database Data Source
The Database data source retrieves data from a database.

{.table-25-75}
| Database Settings    |                                                                                      |
|----------------------|--------------------------------------------------------------------------------------|
| Connection           | The connection key for the database, or "Custom". Database connections are typically configured in `databaseSettings.Production.json`. |
|   Database Type      | Custom connection only. The database type (Sql Server, Sqlite, Postgres or MySql). |
|   Connection String  | Custom connection only. The database connection string.  |
| Command Type         | Text or Stored Procedure.  |
| Command Text         | If command type is `Stored Procedure`, the stored procedure name. If command type is `Text`, a SELECT statement.  Command Text which uses the `EXEC, CALL, EXECUTE, INSERT, DELETE` or other sql keywords (other than SELECT) will not work. |

#### File Data Source
The File data source retrieves data from a file stored in Nucleus.

{.table-25-75}
| File Settings        |                                                                                      |
|----------------------|--------------------------------------------------------------------------------------|
| File                 | The file system provider, folder and file name of a file stored in Nucleus. |
| Path                 | See below. |

### Path
The WebApi and File data sources can parse data in Json, XML, CSV and spreadsheet (xlsx) formats. The expression in the path is used to 
select items from the data source. Parsing works the same, whether it is read from a file, or retrieved using a Http request.

{.table-25-75}
| Data Format          | How Path is interpreted                                                              |
|----------------------|--------------------------------------------------------------------------------------|
| Json                 | Path is a [JsonPath](https://datatracker.ietf.org/doc/rfc9535/) expression. If path is empty, the top level is selected. |
| XML                  | Path is a an [XPath](https://www.w3.org/TR/xpath-31/) expression. If path is empty, the child nodes of the top element are selected. For data in XML format, the child elements **and** the attribute values of the selected nodes are available for display. |
| CSV                  | Path is not used by the CSV parser.  |
| Spreadsheet          | Path is the worksheet name. If path is empty, the first worksheet is selected.  |


### Parameters
For the Database and Web Api data source types, you can configure parameters which are used when retrieving data. 

![Data Viewer Parameters](data-viewer-parameters.png)

{.table-25-75}
| Parameters           |                                                                                      |
|----------------------|--------------------------------------------------------------------------------------|
| Key                  | The parameter key (see below). |
| Value                | The value to send. The value can a literal value, or can contain [Tokens](https://www.nucleus-cms.com/token-replacement/) or special values (see below) which are evaluated and replaced at run time.  |
| Default              | The default value to send if `Value` was evaluated as null. |
| Type                 | The data type of the parameter. |

> A parameter default value can be specified in the "Default" field, or in the token or special value expression in 
the "Value" field. If both are specified, the default from the "Default" field is used.

#### Special Values
In addition to tokens, you can specify special values for parameters, which are used to retrieve values from the current Http request, or from 
other available data. The module checks for special values before it checks for token-replacement tokens.

Special values are specified using a similar syntax to tokens, but use a different prefix. For example, to retrieve a query string value
named `id`, you would specify `[query:id]` as the parameter value. You can use specify a default value and format using the same syntax as 
tokens - `[token,default,format]`. For example: `[query:id,0,D6]`.

{.table-25-75}
| Special Values       |                                                                                      |
|----------------------|--------------------------------------------------------------------------------------|
| query:key            | Use the query string value named specified by 'key'.                                 |
| form:key             | Use the form value specified by 'key'.                                               |

For the Web Api data source, if parameters are specified, they are added to the query string when a Http request 
is sent. The key is used as the query string element name.

For the File data source, parameters are ignored.

For a Database data source, if parameters are specified, they are either stored procedure parameters, or if you 
are using the `Text` command type, you can represent parameters in your SQL statement using @key, where key is the 
parameter key. For example:

```
SELECT * FROM MyTable WHERE Quantity > @qty
```

In this case, the parameter would have a key value of `qty`.

### Layout and Columns

![Data Viewer Columns](data-viewer-columns.png)

{.table-25-75}
|                      |                                                                                      |
|----------------------|--------------------------------------------------------------------------------------|
| Layout               | Data can be displayed in a table or in two columns (tile). |

Once you have configured your data source, you can click 'Refresh Columns' to call the data source to generate 
a list of columns from the values which are returned by the data source.

{.table-25-75}
| Columns              |                                                                                      |
|----------------------|--------------------------------------------------------------------------------------|
| Visible              | (check box). Specifies whether to display the column and its values. |
| Key                  | The column key is auto-detected and is read only. You can click the `Set Heading` button to auto-generate a heading from the key. The module attempts to generate headings with capital letters and spaces. |
| Heading              | The display heading for the column. |
| Alignment            | None/Left/Center/Right. Alignment applies to the heading and to values for the column. |
| Format               | A format string expression used to format the values.  See below. |
| Css Class            | One or more CSS classes (separated by spaces) to apply to the heading and values for the column. |
| Move Up/Down         | You can use the up/down arrows to control the display order for columns. |
| Delete               | Deletes the column data. You will typically only use this if the columns returned by your data source have changed. |

> If you change the data source, click 'Refresh Columns' to update the list of columns. 

> The special heading value `-` (a single dash) can be used to display no heading for a column. In table layout, this will display an empty 
heading cell. In tile layout, this will display no heading for the value, and the value will span both the heading and value areas.

#### Format Strings
You can use .Net format strings to control the display format of values. Refer to the Microsoft documentation on  [Format strings](https://learn.microsoft.com/en-us/dotnet/standard/base-types/formatting-types#format-strings-and-net-types) 
for details.

Format strings are generally more useful for numeric and date/time values, but you can generate output which includes bothj literal values *and* the 
value from the data source by using `{0}` in the format string for a string value. For example, this format string will display a "mailto:" 
hyperlink - in this example the value would be an email address:

```
<a href="mailto:{0}">{0}</a>
```

#### Special Formats
In addition to standard .Net format strings, the Data Viewer module supports some special formats which are useful for 
formatting:

{.table-25-75}
| Special Formats      |                                                                                      |
|----------------------|--------------------------------------------------------------------------------------|
| Markdown             | The value is treated as Markdown format and is converted to Html. The result is not HTML-encoded.  |
| Html                 | The value is treated as un-encoded Html, and is not HTML-encoded. |
| HtmlEncoded          | The value is treated as Html-encoded Html, and is decoded. |
| Raw                  | The value is not HTML-encoded. |
| Email                | The value is displayed as a [mailto:](https://developer.mozilla.org/en-US/docs/Web/HTML/Reference/Elements/a/#linking_to_an_email_address) link. |
| Url                  | The value id displayed as a hyperlink. |
| Url:path,link-text   | The value id displayed as a hyperlink, using the specified link text. |

> The path in a Url format can contain `{0}` to represent the value read from the data source. For example, to create a 
link to another page with the value as a query string parameter, specify a path like:
```
/another-page?id={0},Click here
```

> **WARNING**: Using the `MarkDown`, `Html` or `Raw` formats can be a security risk if the data being 
displayed is not trusted. Only use these formats if you are sure the content being displayed is safe.