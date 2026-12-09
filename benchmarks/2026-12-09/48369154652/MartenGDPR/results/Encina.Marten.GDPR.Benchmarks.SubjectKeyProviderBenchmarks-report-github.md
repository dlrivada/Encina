```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.26 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **141.27 ns** |    **38.123 ns** |   **2.090 ns** |  **0.95** |    **0.01** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,180.12 ns | 2,173.963 ns | 119.162 ns | 14.67 |    0.70 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    73.24 ns |     5.327 ns |   0.292 ns |  0.49 |    0.00 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   148.58 ns |    18.315 ns |   1.004 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
|                        |              |             |              |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **145.98 ns** |    **78.484 ns** |   **4.302 ns** |  **0.99** |    **0.03** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 1,966.35 ns | 4,952.262 ns | 271.450 ns | 13.31 |    1.59 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    72.82 ns |    30.027 ns |   1.646 ns |  0.49 |    0.01 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   147.69 ns |     6.830 ns |   0.374 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
