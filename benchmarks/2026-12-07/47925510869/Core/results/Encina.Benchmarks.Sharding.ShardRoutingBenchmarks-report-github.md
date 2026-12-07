```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **6.914 μs** | **148.222 μs** |  **8.125 μs** | **2.303 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  5.508 μs | 130.297 μs |  7.142 μs | 1.633 μs |  1.77 |    2.53 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  7.525 μs | 186.537 μs | 10.225 μs | 1.833 μs |  2.41 |    3.59 |    3 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          |  7.341 μs | 153.086 μs |  8.391 μs | 2.975 μs |  2.35 |    3.04 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 10.970 μs | 218.709 μs | 11.988 μs | 4.377 μs |  3.52 |    4.39 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  6.960 μs | 149.978 μs |  8.221 μs | 2.574 μs |  2.23 |    2.96 |    2 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  7.071 μs | 146.640 μs |  8.038 μs | 2.924 μs |  2.27 |    2.92 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  8.209 μs | 143.137 μs |  7.846 μs | 4.466 μs |  2.63 |    2.98 |    4 |     144 B |        2.57 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **5.985 μs** | **103.570 μs** |  **5.677 μs** | **2.834 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.492 μs | 114.048 μs |  6.251 μs | 1.993 μs |  1.50 |    1.84 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  7.444 μs | 174.710 μs |  9.576 μs | 2.183 μs |  2.03 |    2.76 |    3 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  6.439 μs | 105.323 μs |  5.773 μs | 3.365 μs |  1.76 |    1.79 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         |  9.070 μs | 120.938 μs |  6.629 μs | 5.578 μs |  2.48 |    2.20 |    5 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  7.571 μs | 160.444 μs |  8.794 μs | 2.504 μs |  2.07 |    2.58 |    3 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  6.724 μs | 123.754 μs |  6.783 μs | 3.355 μs |  1.84 |    2.05 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  8.353 μs | 144.995 μs |  7.948 μs | 3.996 μs |  2.28 |    2.43 |    4 |     144 B |        2.57 |
