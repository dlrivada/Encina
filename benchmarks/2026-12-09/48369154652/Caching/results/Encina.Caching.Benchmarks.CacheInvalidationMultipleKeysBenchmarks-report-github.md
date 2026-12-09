```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean         | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |-------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **41.75 μs** |      **5.069 μs** |     **0.278 μs** |  **1.00** |    **0.00** |  **1.0376** |       **-** |       **-** |  **16.97 KB** |        **1.00** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        |  **3,395.99 μs** |  **9,392.340 μs** |   **514.826 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.57 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       |  **7,707.75 μs** | **37,705.749 μs** | **2,066.779 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.88 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **12,428.03 μs** | **80,665.253 μs** | **4,421.535 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.95 KB** |           **?** |
