using System.Security.Claims;
using AddisEats.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;

namespace AddisEats.Api.Authorization;
// AuthorizationHandler authorizatonn logic እንድንሰራ builtin የሆነ   ነው
// 2 negerochn በ <> ውስጥ ይቀበላል የመጀመሪያው OperationAuthorizationRequirement(ምን አይነት አፕሬሽን ነው ሚሰራው እና ), Resource like order
public class OrderOwnerHandler
    : AuthorizationHandler<OperationAuthorizationRequirement, Order>
{
    // HandleRequirementAsync ሁል ጊዜ ይጠራል እና 3 ነገሮችን ይቀበላል 
    // 1 = AuthorizationHandlerContext  ማነው ለሚለው => ይሄኛው currently ኡተንቲኬትድ የሆነውን user እና ያለውን claim ይሰጣል ልክ ፋይዳ መታወቂያ ኮፒ እንደመስጠት
    // 2 = OperationAuthorizationRequirement  ምን የሚለውን => ሚሰራው ምን እንደሆነ ይቀበላል ለምሳሌ Read or Cancel or what 
    // 3 = Which Resouce =>  currently we use Order resouce 
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        OperationAuthorizationRequirement requirement,
        Order order)
    {
        // ስልክቁጥር መረጃውን ከ context ላይ ይወስዳል ምክንያቱም context ማለት current User ስላለው ፋይዳ መታወቂያ ያልነው
        var customerPhone = context.User.FindFirstValue(
            ClaimTypes.MobilePhone);
        // ከዛ ፍቃዱን ቼክ ያደርገዋል እና ደግሞ ስልክ ቁጥሩም ተመሳሳይ መሆኑን ቼክ ያደርገዋል ምክንያቱም ኦርደሩን ያዘዘው የሱ ስልክ ቁጥር ካልሆነ success አይሆንም ማለት ነው ፤ 
        // ነገር ግን የ customer Role እና order ያደረገው ስልክ እና access ለማድረግ ሚሞክረው user ስልኩ ከተመሳሰለ የራሱ ስለሆነ አክሰስ ማድረግ ይችላል ማለት ነው ስለዚ 
        // ተመሳሳይ Role ቢኖራቸውም ሌላ customer2 መጥቶ የሌላ ሰውን access ማድረግ አይችልም ምክንያቱም phone ስልክ ቁጥራቸው ስለሚለያይ
        if (requirement.Name == OrderOperations.Read.Name &&
            context.User.IsInRole("Customer") &&
            customerPhone == order.CustomerPhone)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}