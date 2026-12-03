```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.75GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.06 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean         | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |-------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **41.21 μs** |      **3.150 μs** |     **0.173 μs** |  **1.00** |    **0.00** |  **1.0376** |       **-** |       **-** |   **17.3 KB** |        **1.00** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        |  **3,926.35 μs** | **23,548.817 μs** | **1,290.790 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.57 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       |  **8,331.45 μs** | **45,958.659 μs** | **2,519.149 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** |  **705.9 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **10,745.08 μs** | **27,615.457 μs** | **1,513.696 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.94 KB** |           **?** |
