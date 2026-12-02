```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.63 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **158.97 ns** |    **24.681 ns** |   **1.353 ns** |  **0.88** |    **0.01** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,132.67 ns | 1,944.118 ns | 106.564 ns | 11.74 |    0.51 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    73.55 ns |     0.855 ns |   0.047 ns |  0.41 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.33 |
| GetExistingKey         | 10           |   181.59 ns |    12.563 ns |   0.689 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
|                        |              |             |              |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **170.05 ns** |     **5.979 ns** |   **0.328 ns** |  **1.01** |    **0.01** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,458.09 ns | 1,647.644 ns |  90.313 ns | 14.67 |    0.47 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    74.29 ns |    10.556 ns |   0.579 ns |  0.44 |    0.00 |    1 | 0.0012 |      - |     104 B |        0.33 |
| GetExistingKey         | 100          |   167.56 ns |    17.210 ns |   0.943 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
