using System.Collections.Generic;

using System.ComponentModel.DataAnnotations;

using System.Threading;

using System.Threading.Tasks;

using Volo.Abp.Application.Services;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare

{

    public interface IHooshvareUserShortcutAppService : IApplicationService

    {

        Task<HooshvareUserShortcutsDto> GetMyAsync(

            string hooshvareKey,

            CancellationToken cancellationToken = default);



        Task<HooshvareUserShortcutsDto> ReplaceAsync(

            ReplaceHooshvareUserShortcutsInput input,

            CancellationToken cancellationToken = default);



        Task<HooshvareUserShortcutsDto> ResetAsync(

            ResetHooshvareUserShortcutsInput input,

            CancellationToken cancellationToken = default);

    }



    public class HooshvareUserShortcutsDto

    {

        public string HooshvareKey { get; set; } = string.Empty;



        public bool IsCustomized { get; set; }



        public List<string> Prompts { get; set; } = [];

    }



    public class ReplaceHooshvareUserShortcutsInput

    {

        [Required]

        [StringLength(HooshvareConsts.MaxKeyLength)]

        public string HooshvareKey { get; set; } = string.Empty;



        public List<string> Prompts { get; set; } = [];

    }



    public class ResetHooshvareUserShortcutsInput

    {

        [Required]

        [StringLength(HooshvareConsts.MaxKeyLength)]

        public string HooshvareKey { get; set; } = string.Empty;

    }

}

