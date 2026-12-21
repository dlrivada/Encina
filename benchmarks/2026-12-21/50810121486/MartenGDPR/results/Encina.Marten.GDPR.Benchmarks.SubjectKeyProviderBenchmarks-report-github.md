```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error         | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|--------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **141.04 ns** |     **14.770 ns** |   **0.810 ns** |  **0.97** |    **0.01** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,199.49 ns |  2,160.907 ns | 118.447 ns | 15.10 |    0.71 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    75.10 ns |      1.571 ns |   0.086 ns |  0.52 |    0.00 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   145.69 ns |     10.490 ns |   0.575 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
|                        |              |             |               |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **149.35 ns** |     **20.185 ns** |   **1.106 ns** |  **1.04** |    **0.01** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,169.73 ns | 17,576.882 ns | 963.448 ns | 21.99 |    5.79 |    3 | 0.0095 | 0.0076 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    72.62 ns |     25.985 ns |   1.424 ns |  0.50 |    0.01 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   144.13 ns |     17.084 ns |   0.936 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
