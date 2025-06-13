Package signing allows developers to digitally sign their extension packages. A valid signature ensures that the package has not been 
modified and can verify the identity of the developer. Package signing is optional. 
> Package signing was implemented in Nucleus version 3.1.

### Using your own certificate
If you have a code signing certificate, you can use it to sign your extension packages. If you do not have a code signing certificate and you 
upload your package to the Nucleus Extensions store, the store will automatically sign the package with the Nucleus Extensions Store code 
signing certificate.

Your code signing certificate must be issued by a trusted Certificate Authority. The signing process involves the following steps:
1. **Obtain a Code Signing Certificate**: Purchase a code signing certificate from a trusted Certificate Authority.
2. **Install your Certificate**: Install the code signing certificate on your development (or build) machine.
3. **Sign Your Package**: Use the code signing certificate to sign your package. 

The extension build script `module.build.targets` is part of Nucleus developer tools. Starting with version 3.1, package signing is automatic. You 
can identify your code signing certificate in one of two ways:

Option 1: Add a `<SigningCertificateIdentity>` element to your project (.csproj) file:

Edit your project file and add a `SigningCertificateIdentity` element. A good place to add the element is within the `<PropertyGroup Label="Nucleus">` 
element that is included in the Nucleus project templates.

    <PropertyGroup Label="Nucleus">
      <!-- existing settings -->
      <SigningCertificateIdentity>1234567890abcdef1234567890abcdef12345678</SigningCertificateIdentity>
    </PropertyGroup>

Option 2: Use an environment variable: 

Set an environment variable named `NUCLEUS_SIGNING_CERTIFICATE_IDENTITY` to the identity of your code signing certificate. The extension 
build script automatically signs all of your packages using the code signing certificate that matches the identity you specify in the 
environment variable if your project file does not contain a `<SigningCertificateIdentity>` element.

The certificate identity can be your certificate thumbprint, serial number, subject key identifier or subject name. If more than one certificate 
in your certificate store matches the identity, signing will fail. The certificate thumbprint is the best identity to use as it is unique.

### Nucleus Extensions Store Signing 
Code signing certificates can be expensive, especially for small developers. To help with this, the Nucleus Extensions store automatically 
signs uploaded packages with its own code signing certificate before saving them. This ensures that packages uploaded to the store have not been 
modified, but does not 

### How it works
When you build your extension, a task in `module.build.targets` automatically signs the package using the specified code signing certificate by generating 
an encrypted hash value, using the private key from your certificate and the package contents (the files in your package zip file, including 
the package.xml (manifest file), but with signature elements of the package.xml file excluded). A `signature` element is automatically added to the 
package.xml file inside your package zip file containing the encrypted hash value, the signing date, and the certificate chain. The signature 
is validated by Nucleus platform when the package is installed or updated. Your original package.xml file is not modified during the signing process.

When your extension is installed by a user, the Nucleus extension manager validates the signature. If the signature is valid, a message is displayed 
identifying the developer who signed the package. If the signature is invalid, an error message is displayed and the package cannot be installed. 

If an extension package is not signed, a warning message is displayed, but the package can still be installed. 
