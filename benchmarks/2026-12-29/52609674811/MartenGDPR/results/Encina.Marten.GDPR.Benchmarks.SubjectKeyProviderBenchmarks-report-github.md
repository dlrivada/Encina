```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **196.14 ns** |    **60.88 ns** |  **3.337 ns** |  **1.03** |    **0.02** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,302.04 ns |   383.34 ns | 21.012 ns | 17.26 |    0.14 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    94.02 ns |    24.58 ns |  1.348 ns |  0.49 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   191.32 ns |    24.92 ns |  1.366 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |             |             |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **183.03 ns** |    **33.55 ns** |  **1.839 ns** |  **0.96** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,355.49 ns | 1,562.63 ns | 85.653 ns | 17.59 |    0.43 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    94.52 ns |    12.73 ns |  0.698 ns |  0.50 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   190.76 ns |    43.15 ns |  2.365 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
