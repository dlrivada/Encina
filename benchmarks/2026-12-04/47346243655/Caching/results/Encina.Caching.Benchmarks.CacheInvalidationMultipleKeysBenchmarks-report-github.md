```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.01 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean         | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |-------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **29.63 μs** |      **1.191 μs** |     **0.065 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |  **17.14 KB** |        **1.00** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        |  **3,102.44 μs** | **12,808.064 μs** |   **702.053 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.58 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       |  **9,621.55 μs** | **41,839.663 μs** | **2,293.373 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.88 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **12,908.70 μs** | **60,335.209 μs** | **3,307.176 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.92 KB** |           **?** |
