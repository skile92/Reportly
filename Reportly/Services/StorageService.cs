using Amazon;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Transfer;
using Microsoft.Extensions.Options;
using Reportly.Settings;

namespace Reportly.Services;

public class StorageService : IStorageService
{
    private readonly IAmazonS3 _s3Client;
    private readonly AwsStorageSettings _settings;

    public StorageService(IOptions<AwsStorageSettings> settings)
    {
        _settings = settings.Value;

        var awsCredentials = new Amazon.Runtime.BasicAWSCredentials(_settings.AccessKey, _settings.SecretKey);
        var awsRegion = RegionEndpoint.GetBySystemName(_settings.Region);

        _s3Client = new AmazonS3Client(awsCredentials, awsRegion);
    }

    public async Task DeleteAsync(string key)
    {
        var request = new DeleteObjectRequest
        {
            BucketName = _settings.BucketName,
            Key = key
        };

        await _s3Client.DeleteObjectAsync(request);
    }

    public async Task AddContentAsync(string key, Stream content)
    {
        var fileTransferUtility = new TransferUtility(_s3Client);

        var request = new TransferUtilityUploadRequest
        {
            InputStream = content,
            Key = key,
            BucketName = _settings.BucketName,
            AutoCloseStream = true
        };

        await fileTransferUtility.UploadAsync(request);
    }

    public async Task<string> GetContentAsync(string key)
    {
        var request = new GetObjectRequest
        {
            BucketName = _settings.BucketName,
            Key = key
        };

        using var response = await _s3Client.GetObjectAsync(request);
        using var reader = new StreamReader(response.ResponseStream);
        
        var content = await reader.ReadToEndAsync();
        return content;        
    }

    public async Task<byte[]> GetAsync(string key)
    {
        var request = new GetObjectRequest
        {
            BucketName = _settings.BucketName,
            Key = key
        };

        using var response = await _s3Client.GetObjectAsync(request);

        using var memoryStream = new MemoryStream();
        await response.ResponseStream.CopyToAsync(memoryStream);

        return memoryStream.ToArray();
    }
}
