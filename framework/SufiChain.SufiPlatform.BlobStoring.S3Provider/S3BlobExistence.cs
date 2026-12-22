using System;
using System.Net;
using Amazon.S3;

namespace SufiChain.SufiPlatform.BlobStoring.S3Provider;

public static class S3BlobExistence
{
    public static bool IsMissingObject(AmazonS3Exception exception)
    {
        return IsMissingObject(exception.StatusCode, exception.ErrorCode);
    }

    public static bool IsMissingObject(HttpStatusCode statusCode, string? errorCode)
    {
        if (statusCode == HttpStatusCode.NotFound)
        {
            return true;
        }

        return string.Equals(errorCode, "NotFound", StringComparison.OrdinalIgnoreCase)
            || string.Equals(errorCode, "NoSuchKey", StringComparison.OrdinalIgnoreCase)
            || string.Equals(errorCode, "NoSuchBucket", StringComparison.OrdinalIgnoreCase)
            || string.Equals(errorCode, "404", StringComparison.OrdinalIgnoreCase);
    }
}
