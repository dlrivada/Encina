```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.9 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **28.42 μs** |      **9.330 μs** |     **0.511 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |  **17.37 KB** |        **1.00** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **2,858.49 μs** |  **7,877.134 μs** |   **431.772 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.59 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **5,919.67 μs** | **21,055.248 μs** | **1,154.109 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.88 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **9,727.23 μs** | **47,944.640 μs** | **2,628.007 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** |  **885.9 KB** |           **?** |
