```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.76 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                 | SubjectCount | Mean        | Error      | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-----------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **191.71 ns** |   **1.060 ns** |   **1.586 ns** |  **0.96** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,812.14 ns | 118.222 ns | 169.550 ns | 19.00 |    0.85 |    4 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    98.47 ns |   0.523 ns |   0.782 ns |  0.49 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   200.64 ns |   1.152 ns |   1.689 ns |  1.00 |    0.00 |    3 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |             |            |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **181.41 ns** |   **1.889 ns** |   **2.769 ns** |  **0.90** |    **0.03** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,757.01 ns |  98.726 ns | 141.590 ns | 18.67 |    0.83 |    4 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |   105.01 ns |   5.597 ns |   8.378 ns |  0.52 |    0.04 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   201.33 ns |   3.311 ns |   4.956 ns |  1.00 |    0.00 |    3 | 0.0186 |      - |     312 B |        1.00 |
