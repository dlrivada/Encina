```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.64 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **158.39 ns** |    **28.192 ns** |   **1.545 ns** |  **1.00** |    **0.01** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,170.42 ns | 2,010.172 ns | 110.184 ns | 13.73 |    0.61 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    72.44 ns |     7.210 ns |   0.395 ns |  0.46 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.33 |
| GetExistingKey         | 10           |   158.13 ns |    21.047 ns |   1.154 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
|                        |              |             |              |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **157.38 ns** |    **63.101 ns** |   **3.459 ns** |  **0.96** |    **0.02** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,159.89 ns | 3,053.587 ns | 167.377 ns | 13.11 |    0.88 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    82.91 ns |     6.952 ns |   0.381 ns |  0.50 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.33 |
| GetExistingKey         | 100          |   164.75 ns |    10.519 ns |   0.577 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
