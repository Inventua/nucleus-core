using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nucleus.Modules.Account.ViewModels;

internal interface IUserProfileViewModel
{
  public Nucleus.Abstractions.Models.User User { get; set; }
}
