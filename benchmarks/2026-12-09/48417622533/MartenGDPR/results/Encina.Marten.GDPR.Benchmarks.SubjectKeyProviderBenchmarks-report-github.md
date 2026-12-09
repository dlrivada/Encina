```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.57 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **104.64 ns** |     **7.883 ns** |   **0.432 ns** |  **0.95** |    **0.00** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,722.42 ns | 1,829.307 ns | 100.270 ns | 24.63 |    0.79 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    59.74 ns |    41.521 ns |   2.276 ns |  0.54 |    0.02 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   110.55 ns |     5.408 ns |   0.296 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |             |              |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **104.09 ns** |    **37.476 ns** |   **2.054 ns** |  **0.94** |    **0.03** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,675.22 ns | 1,018.806 ns |  55.844 ns | 24.14 |    0.75 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    56.62 ns |    24.270 ns |   1.330 ns |  0.51 |    0.02 |    1 | 0.0095 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   110.86 ns |    58.045 ns |   3.182 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
