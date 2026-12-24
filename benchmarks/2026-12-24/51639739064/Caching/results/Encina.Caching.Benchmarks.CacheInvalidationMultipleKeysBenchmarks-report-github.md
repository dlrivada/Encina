```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.44GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error        | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|-------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **20.75 μs** |     **10.55 μs** |     **0.579 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |  **17.23 KB** |        **1.00** |
|                             |          |             |              |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **2,018.29 μs** |  **6,882.85 μs** |   **377.272 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **368.79 KB** |           **?** |
|                             |          |             |              |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **5,448.21 μs** | **26,908.86 μs** | **1,474.965 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.88 KB** |           **?** |
|                             |          |             |              |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **8,968.69 μs** | **34,130.47 μs** | **1,870.806 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **914.88 KB** |           **?** |
