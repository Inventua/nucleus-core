
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Nucleus.Abstractions.Managers;
using Nucleus.Abstractions.Models;
using Nucleus.Abstractions.Models.Mail;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.MfaProviders.Email;

public static class SiteSettingsHelper
{
  public static async Task<IEnumerable<MailTemplate>> GetMailTemplates(HttpContext context)
  {
    Context nucleusContext = context.RequestServices.GetService<Context>();
    IMailTemplateManager mailTemplateManager = context.RequestServices.GetService<IMailTemplateManager>();

    return await mailTemplateManager.List(nucleusContext.Site, typeof(Models.MailTemplateData));
  }
}
