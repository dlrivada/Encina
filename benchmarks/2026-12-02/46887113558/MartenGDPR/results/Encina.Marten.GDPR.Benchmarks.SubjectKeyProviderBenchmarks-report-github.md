```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.93 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **192.91 ns** |    **34.540 ns** |  **1.893 ns** |  **1.08** |    **0.01** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 3,156.88 ns |   440.779 ns | 24.161 ns | 17.64 |    0.12 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    90.81 ns |     3.151 ns |  0.173 ns |  0.51 |    0.00 |    1 | 0.0062 |      - |     104 B |        0.33 |
| GetExistingKey         | 10           |   178.93 ns |     8.316 ns |  0.456 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
|                        |              |             |              |           |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **182.56 ns** |     **6.975 ns** |  **0.382 ns** |  **1.05** |    **0.00** |    **2** | **0.0191** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 3,200.52 ns | 1,410.835 ns | 77.333 ns | 18.45 |    0.39 |    3 | 0.0534 | 0.0496 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    82.17 ns |     2.293 ns |  0.126 ns |  0.47 |    0.00 |    1 | 0.0062 |      - |     104 B |        0.33 |
| GetExistingKey         | 100          |   173.49 ns |    15.849 ns |  0.869 ns |  1.00 |    0.00 |    2 | 0.0186 |      - |     312 B |        1.00 |
