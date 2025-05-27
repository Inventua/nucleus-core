## IndexNow
The **IndexNow extension for Nucleus** automatically sends notifications to search engines when your web site content changes.

[IndexNow](https://www.indexnow.org/) is a service used to inform search engines and web crawlers (search engines) about site content 
changes. IndexNow-enabled search engines share all submitted notifications with all other IndexNow-enabled search engines, so you just 
need to notify one endpoint.

IndexNow is supported by several major search engines including Microsoft Bing, Yandex, Seznam.cz, and Naver. Google is not currently 
participating, but they are testing the protocol and may adopt it in the future. 

### Benefits

#### Faster Indexing:
IndexNow allows website owners to inform search engines about changes to their site, leading to faster indexing and more up-to-date 
search results. 

#### Increased Efficiency:
By using the IndexNow protocol, search engines can be more efficient in crawling and updating their indices. 

#### More Control:
IndexNow gives website owners more control over how their content is indexed and displayed in search results. 

The IndexNow extension settings are accessed in the `Manage` control panel. 

## Settings

{.table-25-75}
|                     |                                                                                      |
|---------------------|--------------------------------------------------------------------------------------|
| Service Url | Specifies the service Url for an IndexNow service. A list is available at https://www.indexnow.org/faq.  |
| API Key | Specifies your API key, which is used by IndexNow services to verify ownership of your site. Use https://www.bing.com/indexnow/getstarted#implementation to generate a key.  |
| Use Ssl | Specifies whether to use SSL for Urls that you submit to IndexNow.  If your web server supports it, you should use SSL.  |

> API Key:
The IndexNow documentation states that you must host your API key in a file on your site but that is not the case when using the Nucleus extension. Just 
enter your API key in the settings page and the extension will automatically respond to queries from IndexNow services.

## How it works
The extension listens for **create, update and delete** events on pages, page modules and content (see limitations) and queues a notification. The queue is 
processed every 60 seconds and notifications are send to your IndexNow service. If another page update is detected before the queue is processed, the existing 
update is replaced so that we do not send multiple updates for the same page within 60 seconds.

## Limitations
The extension listens for **create, update and delete** events on pages, page modules (module settings) and "content". *Content* is the shared Nucleus entity 
used to store content for the Text-Html and Multi-Content modules and is also used by some other extensions.

Most changes to module data or settings will involve a save event for the relevant page module and will be detected, but some modules (like forums) manage 
their own content and changes are not automatically detected.
