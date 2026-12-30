```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.41 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **150.77 ns** |    **41.569 ns** |   **2.279 ns** |  **1.02** |    **0.02** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,161.07 ns | 2,301.282 ns | 126.141 ns | 14.66 |    0.76 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    71.81 ns |    13.399 ns |   0.734 ns |  0.49 |    0.01 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   147.41 ns |    34.738 ns |   1.904 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
|                        |              |             |              |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **151.41 ns** |    **10.519 ns** |   **0.577 ns** |  **1.06** |    **0.01** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,028.19 ns | 1,348.345 ns |  73.907 ns | 14.23 |    0.49 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    72.14 ns |     4.418 ns |   0.242 ns |  0.51 |    0.01 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   142.54 ns |    40.074 ns |   2.197 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
