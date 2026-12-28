```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.44 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                 | SubjectCount | Mean        | Error        | StdDev     | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------- |------------- |------------:|-------------:|-----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| **GetOrCreateExistingKey** | **10**           |   **141.75 ns** |    **11.310 ns** |   **0.620 ns** |  **0.99** |    **0.00** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 10           | 2,303.34 ns |   967.700 ns |  53.043 ns | 16.06 |    0.32 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 10           |    81.55 ns |     8.365 ns |   0.459 ns |  0.57 |    0.00 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 10           |   143.41 ns |     5.301 ns |   0.291 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
|                        |              |             |              |            |       |         |      |        |        |           |             |
| **GetOrCreateExistingKey** | **100**          |   **147.68 ns** |    **59.515 ns** |   **3.262 ns** |  **1.04** |    **0.02** |    **2** | **0.0038** |      **-** |     **320 B** |        **1.03** |
| CreateNewKey           | 100          | 2,118.03 ns | 2,082.748 ns | 114.162 ns | 14.93 |    0.70 |    3 | 0.0076 | 0.0038 |     936 B |        3.00 |
| CheckIsForgotten       | 100          |    73.34 ns |     9.631 ns |   0.528 ns |  0.52 |    0.00 |    1 | 0.0019 |      - |     160 B |        0.51 |
| GetExistingKey         | 100          |   141.86 ns |    10.517 ns |   0.576 ns |  1.00 |    0.00 |    2 | 0.0036 |      - |     312 B |        1.00 |
