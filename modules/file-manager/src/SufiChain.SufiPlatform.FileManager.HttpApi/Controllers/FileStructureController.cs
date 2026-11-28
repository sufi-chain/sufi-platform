using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SufiChain.SufiPlatform.FileManager.FileStructures;
using SufiChain.SufiPlatform.FileManager.Permissions;
using Volo.Abp;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;

namespace SufiChain.SufiPlatform.FileManager.Controllers;

[Area(FileManagerRemoteServiceConsts.ModuleName)]
[RemoteService(Name = FileManagerRemoteServiceConsts.RemoteServiceName)]
[Route("api/file-manager/file-structures")]
public class FileStructureController : SufiControllerBase, IFileStructureAppService
{
    private readonly IFileStructureAppService _fileStructureAppService;

    public FileStructureController(IFileStructureAppService fileStructureAppService)
    {
        _fileStructureAppService = fileStructureAppService;
    }

    [HttpGet]
    [Authorize(FileManagerPermissions.FileStructures.Default)]
    public virtual Task<PagedResultDto<FileStructureDto>> GetListAsync([FromQuery] PagedAndSortedResultRequestDto input)
    {
        return _fileStructureAppService.GetListAsync(input);
    }

    [HttpGet]
    [Route("{id}")]
    [Authorize(FileManagerPermissions.FileStructures.Default)]
    public virtual Task<FileStructureDto> GetAsync(Guid id)
    {
        return _fileStructureAppService.GetAsync(id);
    }

    [HttpGet]
    [Route("by-key/{key}")]
    [Authorize(FileManagerPermissions.FileItems.Default)]
    public virtual Task<FileStructureDto> GetByKeyAsync(string key)
    {
        return _fileStructureAppService.GetByKeyAsync(key);
    }

    [HttpGet]
    [Route("upload-options")]
    [Authorize(FileManagerPermissions.FileItems.Default)]
    public virtual Task<List<FileStructureUploadOptionDto>> GetUploadOptionsAsync()
    {
        return _fileStructureAppService.GetUploadOptionsAsync();
    }

    [HttpGet]
    [Route("exists/{key}")]
    [Authorize(FileManagerPermissions.FileStructures.Default)]
    public virtual Task<bool> ExistsAsync(string key)
    {
        return _fileStructureAppService.ExistsAsync(key);
    }

    [HttpPost]
    [Authorize(FileManagerPermissions.FileStructures.Create)]
    public virtual Task<FileStructureDto> CreateAsync(CreateUpdateFileStructureDto input)
    {
        return _fileStructureAppService.CreateAsync(input);
    }

    [HttpPut]
    [Route("{id}")]
    [Authorize(FileManagerPermissions.FileStructures.Update)]
    public virtual Task<FileStructureDto> UpdateAsync(Guid id, CreateUpdateFileStructureDto input)
    {
        return _fileStructureAppService.UpdateAsync(id, input);
    }

    [HttpDelete]
    [Route("{id}")]
    [Authorize(FileManagerPermissions.FileStructures.Delete)]
    public virtual Task DeleteAsync(Guid id)
    {
        return _fileStructureAppService.DeleteAsync(id);
    }

    [HttpGet]
    [Route("defaults/{key}")]
    [Authorize(FileManagerPermissions.FileStructures.Default)]
    public virtual Task<FileStructureDefaultDto?> GetDefaultConfigAsync(string key)
    {
        return _fileStructureAppService.GetDefaultConfigAsync(key);
    }

    [HttpGet]
    [Route("defaults")]
    [Authorize(FileManagerPermissions.FileStructures.Default)]
    public virtual Task<List<FileStructureDefaultDto>> GetAllDefaultConfigsAsync()
    {
        return _fileStructureAppService.GetAllDefaultConfigsAsync();
    }

    [HttpPost]
    [Route("{id}/reset-to-default")]
    [Authorize(FileManagerPermissions.FileStructures.Update)]
    public virtual Task<FileStructureDto> ResetToDefaultAsync(Guid id)
    {
        return _fileStructureAppService.ResetToDefaultAsync(id);
    }

    [HttpGet]
    [Route("{id}/is-modified")]
    [Authorize(FileManagerPermissions.FileStructures.Default)]
    public virtual Task<bool> IsModifiedFromDefaultAsync(Guid id)
    {
        return _fileStructureAppService.IsModifiedFromDefaultAsync(id);
    }


}
