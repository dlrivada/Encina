```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean         | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |-------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **40.84 μs** |      **2.216 μs** |     **0.121 μs** |  **1.00** |    **0.00** |  **0.6714** |       **-** |       **-** |  **17.31 KB** |        **1.00** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        |  **3,593.25 μs** |  **9,292.879 μs** |   **509.374 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** |  **362.6 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       |  **3,579.26 μs** |  **9,476.697 μs** |   **519.450 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **365.88 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **10,638.40 μs** | **50,961.921 μs** | **2,793.395 μs** |     **?** |       **?** | **19.5313** | **17.5781** | **17.5781** | **914.44 KB** |           **?** |
