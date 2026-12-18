using Microsoft.Extensions.Options;
using TestProject_MapLarge.Configuration;

namespace TestProject_MapLarge.Services.MultiStorage;

public class Storages
{
    public class InternalStorage : IStorage
    {
        private readonly FileSystemOptions _options;

        public InternalStorage(IOptions<FileSystemOptions> options)
        {
            _options = options.Value;
        }

        public string RootPath => _options.HomeDirectory;
    }

    public class ExternalStorage : IStorage
    {
        private readonly FileSystemOptions _options;

        public ExternalStorage(IOptions<FileSystemOptions> options)
        {
            _options = options.Value;
        }

        public string RootPath => _options.ExternalDirectory
            ?? throw new InvalidOperationException("External storage path is not set");
    }
}
