```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.38GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **135.93 ns** |    **37.274 ns** |   **2.043 ns** |  **0.93** |    **0.01** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,021.54 ns | 6,118.068 ns | 335.352 ns | 13.83 |    1.99 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    69.32 ns |    17.120 ns |   0.938 ns |  0.47 |    0.01 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   146.20 ns |    24.315 ns |   1.333 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
|                        |              |             |              |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **138.37 ns** |    **12.744 ns** |   **0.699 ns** |  **0.97** |    **0.01** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,159.84 ns | 2,343.487 ns | 128.454 ns | 15.14 |    0.80 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    72.61 ns |     2.292 ns |   0.126 ns |  0.51 |    0.01 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   142.68 ns |    34.706 ns |   1.902 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
