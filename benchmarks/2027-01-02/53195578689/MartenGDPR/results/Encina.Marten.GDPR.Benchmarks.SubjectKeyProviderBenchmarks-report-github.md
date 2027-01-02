```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.06 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error      | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **137.42 ns** |   **6.429 ns** |  **0.352 ns** |  **0.86** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,081.72 ns | 845.926 ns | 46.368 ns | 19.31 |    0.28 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    71.02 ns |   7.818 ns |  0.429 ns |  0.44 |    0.00 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   159.61 ns |  21.509 ns |  1.179 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |             |            |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **139.76 ns** |  **22.426 ns** |  **1.229 ns** |  **0.91** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,958.49 ns | 920.052 ns | 50.431 ns | 19.25 |    0.29 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    67.97 ns |   7.637 ns |  0.419 ns |  0.44 |    0.00 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   153.65 ns |  11.610 ns |  0.636 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
