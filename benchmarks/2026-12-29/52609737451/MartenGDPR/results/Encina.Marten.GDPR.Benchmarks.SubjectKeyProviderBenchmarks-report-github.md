```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.38GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.09 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **198.43 ns** |  **20.376 ns** |  **1.117 ns** |  **0.99** |    **0.00** |    **2** | **0.0126** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,423.07 ns | 954.939 ns | 52.343 ns | 17.07 |    0.23 |    3 | 0.0343 | 0.0305 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    98.13 ns |  15.397 ns |  0.844 ns |  0.49 |    0.00 |    1 | 0.0063 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   200.54 ns |   3.415 ns |  0.187 ns |  1.00 |    0.00 |    2 | 0.0124 |      - |     312 B |        1.00 |
|                        |              |             |            |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **195.35 ns** |  **20.411 ns** |  **1.119 ns** |  **0.97** |    **0.01** |    **2** | **0.0126** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,292.24 ns | 910.575 ns | 49.912 ns | 16.28 |    0.22 |    3 | 0.0343 | 0.0305 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    94.09 ns |   4.628 ns |  0.254 ns |  0.47 |    0.00 |    1 | 0.0063 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   202.25 ns |   9.577 ns |  0.525 ns |  1.00 |    0.00 |    2 | 0.0124 |      - |     312 B |        1.00 |
