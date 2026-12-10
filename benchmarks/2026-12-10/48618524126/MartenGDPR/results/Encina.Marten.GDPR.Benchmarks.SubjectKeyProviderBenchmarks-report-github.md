```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **137.93 ns** |    **49.97 ns** |  **2.739 ns** |  **0.87** |    **0.02** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,999.87 ns |   875.59 ns | 47.994 ns | 19.01 |    0.32 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    73.67 ns |    19.26 ns |  1.056 ns |  0.47 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   157.85 ns |    30.82 ns |  1.689 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |             |             |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **142.90 ns** |    **47.61 ns** |  **2.610 ns** |  **0.94** |    **0.02** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,987.12 ns | 1,107.67 ns | 60.715 ns | 19.62 |    0.36 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    82.90 ns |    49.00 ns |  2.686 ns |  0.54 |    0.02 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   152.22 ns |    18.18 ns |  0.996 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
