## Azure Communication Services SMS Provider Extension
The Azure Communication Services SMS Provider Extension adds support for sending SMS messages using an Azure SMS Communications service.

### Azure Setup

1. Create an [Azure Communication Services resource](https://learn.microsoft.com/en-us/azure/communication-services/quickstarts/create-communication-resource?tabs=azure-portal) in the Azure portal.
2. In the Azure portal, navigate to your Communication Services resource and select **Keys and Connection Strings** from the left-hand menu. Copy one of the connection strings; you will need it later.
3. In the Azure portal, navigate to your Communication Services resource and select **Phone Numbers** from the left-hand menu. If you do not already have a phone number, click **Get a number** to acquire one. Make note of the phone number you will use as the sender SMS address.
4. (Optional) If you want to send SMS messages to phone numbers in countries other than the country associated with your Azure Communication Services resource, you may need to [enable SMS capabilities for those countries](https://learn.microsoft.com/en-us/azure/communication-services/quickstarts/sms-enable-capabilities?tabs=azure-portal).

### Nucleus Setup
1. Install the Nucleus [Azure Sms Communications](/store/home/inventua/azure-sms-communication) extension.
2. In Nucleus, after logging on as a system administrator or site administator, click "Manage" and then click "Communications Settings".
3. Select "Azure SMS Communications" from the *Default SMS Client* drop-down list. Paste your connection string and enter your
sender SMS address.

Use the "Send Test" form at the bottom of the page to test your settings, then click "Save Changes". 