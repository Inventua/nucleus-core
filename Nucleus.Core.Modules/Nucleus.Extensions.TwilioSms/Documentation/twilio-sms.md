## Twilio SMS Provider Extension
The Twilio SMS Provider Extension adds support for sending SMS messages using a Twilio SMS service.  https://www.twilio.com/

### Twilio Setup
1. Set up your [Twilio Messaging Service](https://www.twilio.com/docs/messaging/tutorials/send-messages-with-messaging-services).
2. In the Twilio Account Management page, select Manage account/General Settings. Copy your account SID.
3. In the Twilio Account Management page, select API keys and tokens. Create an Auth token and copy it.

### Nucleus Setup
1. Install the Nucleus [Twilio Sms](/store/home/inventua/twilio-sms) extension.
2. In Nucleus, after logging on as a system administrator or site administator, click "Manage" and then click "Communications Settings".
3. Select "Twilio SMS" from the *Default SMS Client* drop-down list. Paste your account SID and Auth token and enter your
sender SMS address.

Use the "Send Test" form at the bottom of the page to test your settings, then click "Save Changes". 
