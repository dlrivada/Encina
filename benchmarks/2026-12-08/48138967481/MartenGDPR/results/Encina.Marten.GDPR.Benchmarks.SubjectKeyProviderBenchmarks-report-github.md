```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean       | Error       | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |-----------:|------------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **235.2 ns** |    **34.44 ns** |  **1.89 ns** |  **0.98** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,494.7 ns | 1,750.95 ns | 95.98 ns | 14.52 |    0.35 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |   114.2 ns |     9.13 ns |  0.50 ns |  0.47 |    0.00 |    1 | 0.0062 |      - |     104 B |        0.33 |
| GetExistingKey         | 10           |   240.7 ns |    27.33 ns |  1.50 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |            |             |          |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **233.9 ns** |    **47.44 ns** |  **2.60 ns** |  **0.98** |    **0.02** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,399.7 ns | 1,605.72 ns | 88.02 ns | 14.18 |    0.45 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |   110.1 ns |     8.98 ns |  0.49 ns |  0.46 |    0.01 |    1 | 0.0062 |      - |     104 B |        0.33 |
| GetExistingKey         | 100          |   239.9 ns |   111.63 ns |  6.12 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
