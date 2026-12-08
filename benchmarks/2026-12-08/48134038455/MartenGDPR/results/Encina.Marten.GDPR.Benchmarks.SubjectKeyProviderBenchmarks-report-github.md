```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.35 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean       | Error       | StdDev   | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |-----------:|------------:|---------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **223.2 ns** |    **60.08 ns** |  **3.29 ns** |  **1.02** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,617.8 ns |   789.81 ns | 43.29 ns | 16.47 |    0.20 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |   112.2 ns |    18.66 ns |  1.02 ns |  0.51 |    0.01 |    1 | 0.0062 |      - |     104 B |        0.33 |
| GetExistingKey         | 10           |   219.7 ns |    28.80 ns |  1.58 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |            |             |          |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **216.6 ns** |    **33.30 ns** |  **1.83 ns** |  **0.97** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,503.8 ns | 1,076.60 ns | 59.01 ns | 15.64 |    0.27 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |   108.5 ns |     3.11 ns |  0.17 ns |  0.48 |    0.00 |    1 | 0.0062 |      - |     104 B |        0.33 |
| GetExistingKey         | 100          |   224.0 ns |    41.30 ns |  2.26 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
