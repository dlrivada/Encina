```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.99GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                 | SubjectCount | Mean       | Error     | StdDev    | Median     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |-----------:|----------:|----------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **221.6 ns** |   **1.30 ns** |   **1.91 ns** |   **221.6 ns** |  **0.89** |    **0.05** |    **2** | **0.0200** |      **-** |     **336 B** |        **1.02** |
| CreateNewKey           | 10           | 4,282.0 ns |  89.41 ns | 119.36 ns | 4,276.8 ns | 17.12 |    1.01 |    4 | 0.0534 | 0.0496 |     952 B |        2.90 |
| CheckIsForgotten       | 10           |   116.4 ns |   1.98 ns |   2.90 ns |   118.6 ns |  0.47 |    0.03 |    1 | 0.0067 |      - |     112 B |        0.34 |
| GetExistingKey         | 10           |   250.9 ns |   8.90 ns |  13.32 ns |   251.0 ns |  1.00 |    0.07 |    3 | 0.0196 |      - |     328 B |        1.00 |
|                        |              |            |           |           |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **222.8 ns** |   **0.66 ns** |   **0.97 ns** |   **222.6 ns** |  **0.94** |    **0.01** |    **2** | **0.0200** |      **-** |     **336 B** |        **1.02** |
| CreateNewKey           | 100          | 4,273.2 ns | 108.44 ns | 155.51 ns | 4,293.3 ns | 18.06 |    0.65 |    4 | 0.0534 | 0.0496 |     952 B |        2.90 |
| CheckIsForgotten       | 100          |   110.1 ns |   0.87 ns |   1.25 ns |   110.1 ns |  0.47 |    0.01 |    1 | 0.0067 |      - |     112 B |        0.34 |
| GetExistingKey         | 100          |   236.7 ns |   0.65 ns |   0.97 ns |   236.8 ns |  1.00 |    0.01 |    3 | 0.0196 |      - |     328 B |        1.00 |
