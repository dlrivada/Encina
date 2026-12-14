```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.56GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.72 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **134.58 ns** |  **20.116 ns** |  **1.103 ns** |  **0.94** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,869.45 ns | 777.779 ns | 42.633 ns | 20.08 |    0.28 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    68.70 ns |  17.386 ns |  0.953 ns |  0.48 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   142.89 ns |  15.393 ns |  0.844 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |             |            |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **134.39 ns** |   **6.355 ns** |  **0.348 ns** |  **0.95** |    **0.00** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,832.78 ns | 507.664 ns | 27.827 ns | 19.93 |    0.18 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    66.21 ns |  13.839 ns |  0.759 ns |  0.47 |    0.00 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   142.15 ns |   6.789 ns |  0.372 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
