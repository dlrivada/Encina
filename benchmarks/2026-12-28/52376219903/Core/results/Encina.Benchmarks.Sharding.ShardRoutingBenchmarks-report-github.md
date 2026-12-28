```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.48GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.27 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev   | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|---------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **7.535 μs** | **166.159 μs** | **9.108 μs** | **2.798 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  6.287 μs | 140.900 μs | 7.723 μs | 2.166 μs |  2.05 |    2.94 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 3          |  7.596 μs | 162.986 μs | 8.934 μs | 2.936 μs |  2.47 |    3.43 |    2 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 3          |  8.496 μs | 162.665 μs | 8.916 μs | 4.265 μs |  2.77 |    3.53 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.538 μs | 169.480 μs | 9.290 μs | 5.016 μs |  3.11 |    3.76 |    3 |     968 B |        8.64 |
| GetAllShardIds                   | 3          |  8.150 μs | 175.328 μs | 9.610 μs | 3.137 μs |  2.65 |    3.69 |    2 |     104 B |        0.93 |
| GetShardConnectionString         | 3          |  7.601 μs | 163.864 μs | 8.982 μs | 2.810 μs |  2.48 |    3.45 |    2 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 3          | 10.200 μs | 178.190 μs | 9.767 μs | 5.782 μs |  3.32 |    3.98 |    3 |     200 B |        1.79 |
|                                  |            |           |            |          |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.616 μs** | **119.507 μs** | **6.551 μs** | **4.581 μs** |  **1.00** |    **0.00** |    **2** |     **112 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.773 μs | 105.278 μs | 5.771 μs | 2.822 μs |  1.16 |    1.30 |    1 |     104 B |        0.93 |
| &#39;Directory routing&#39;              | 50         |  5.986 μs | 103.994 μs | 5.700 μs | 3.444 μs |  1.20 |    1.30 |    1 |      80 B |        0.71 |
| &#39;Geo routing&#39;                    | 50         |  7.513 μs | 116.270 μs | 6.373 μs | 4.593 μs |  1.51 |    1.50 |    2 |     152 B |        1.36 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 10.944 μs | 131.982 μs | 7.234 μs | 7.587 μs |  2.20 |    1.86 |    4 |     968 B |        8.64 |
| GetAllShardIds                   | 50         |  7.025 μs | 110.985 μs | 6.083 μs | 4.254 μs |  1.41 |    1.42 |    2 |     480 B |        4.29 |
| GetShardConnectionString         | 50         |  8.543 μs |  98.969 μs | 5.425 μs | 6.149 μs |  1.72 |    1.42 |    3 |     120 B |        1.07 |
| &#39;Directory add + lookup&#39;         | 50         |  9.293 μs | 126.146 μs | 6.914 μs | 6.567 μs |  1.87 |    1.70 |    3 |     200 B |        1.79 |
