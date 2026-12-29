```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **183.88 ns** |    **26.24 ns** |  **1.438 ns** |  **0.97** |    **0.03** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,643.79 ns | 1,766.72 ns | 96.840 ns | 19.17 |    0.73 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    91.48 ns |    14.19 ns |  0.778 ns |  0.48 |    0.01 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   190.24 ns |   122.75 ns |  6.728 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |             |             |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **183.00 ns** |    **25.99 ns** |  **1.425 ns** |  **0.80** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,607.11 ns |   451.82 ns | 24.766 ns | 15.85 |    0.12 |    4 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    90.62 ns |    11.33 ns |  0.621 ns |  0.40 |    0.00 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   227.53 ns |    24.54 ns |  1.345 ns |  1.00 |    0.00 |    3 | 0.0186 |      - |     312 B |        1.00 |
