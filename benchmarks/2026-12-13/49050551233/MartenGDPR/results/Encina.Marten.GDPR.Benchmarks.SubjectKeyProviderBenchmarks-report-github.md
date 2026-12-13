```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.30GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.89 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                 | SubjectCount | Mean        | Error      | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-----------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |    **96.20 ns** |   **1.350 ns** |   **1.892 ns** |  **0.87** |    **0.03** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,926.97 ns | 128.348 ns | 179.926 ns | 26.41 |    1.70 |    4 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    56.77 ns |   0.469 ns |   0.687 ns |  0.51 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   110.89 ns |   1.742 ns |   2.554 ns |  1.00 |    0.00 |    3 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |             |            |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **102.22 ns** |   **1.074 ns** |   **1.575 ns** |  **0.95** |    **0.02** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,983.79 ns |  90.395 ns | 126.721 ns | 27.65 |    1.24 |    4 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    55.38 ns |   0.572 ns |   0.821 ns |  0.51 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   107.95 ns |   1.288 ns |   1.806 ns |  1.00 |    0.00 |    3 | 0.0186 |      - |     312 B |        1.00 |
