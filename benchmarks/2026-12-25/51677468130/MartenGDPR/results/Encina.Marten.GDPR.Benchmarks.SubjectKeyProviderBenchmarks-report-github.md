```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.43 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                 | SubjectCount | Mean        | Error     | StdDev     | Median      | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|----------:|-----------:|------------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **137.69 ns** |  **0.753 ns** |   **1.080 ns** |   **137.81 ns** |  **0.95** |    **0.02** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,246.90 ns | 67.182 ns |  96.351 ns | 3,234.67 ns | 22.47 |    0.73 |    4 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    68.60 ns |  0.996 ns |   1.397 ns |    67.75 ns |  0.47 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   144.55 ns |  1.387 ns |   2.077 ns |   143.58 ns |  1.00 |    0.00 |    3 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |             |           |            |             |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **137.48 ns** |  **0.522 ns** |   **0.781 ns** |   **137.30 ns** |  **0.96** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,230.67 ns | 99.049 ns | 142.053 ns | 3,235.74 ns | 22.46 |    0.98 |    4 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    69.43 ns |  0.807 ns |   1.131 ns |    68.98 ns |  0.48 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   143.88 ns |  0.751 ns |   1.077 ns |   143.71 ns |  1.00 |    0.00 |    3 | 0.0186 |      - |     312 B |        1.00 |
