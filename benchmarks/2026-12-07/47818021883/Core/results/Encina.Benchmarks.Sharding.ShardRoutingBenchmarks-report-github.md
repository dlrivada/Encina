```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.33 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **8.573 μs** | **182.266 μs** |  **9.991 μs** | **2.925 μs** |  **1.00** |    **0.00** |    **1** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.781 μs | 167.217 μs |  9.166 μs | 2.564 μs |  1.98 |    2.62 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  8.116 μs | 161.365 μs |  8.845 μs | 3.287 μs |  2.07 |    2.57 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          | 10.286 μs | 182.086 μs |  9.981 μs | 4.939 μs |  2.62 |    2.99 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          | 13.492 μs | 236.229 μs | 12.949 μs | 6.502 μs |  3.44 |    3.89 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 3          | 12.713 μs | 301.575 μs | 16.530 μs | 3.406 μs |  3.24 |    4.63 |    3 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  9.508 μs | 161.468 μs |  8.851 μs | 5.100 μs |  2.42 |    2.68 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          | 10.223 μs | 164.432 μs |  9.013 μs | 5.440 μs |  2.60 |    2.78 |    2 |     144 B |        2.57 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         | **10.339 μs** | **160.936 μs** |  **8.821 μs** | **5.580 μs** |  **1.00** |    **0.00** |    **4** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  7.364 μs | 149.117 μs |  8.174 μs | 2.745 μs |  1.06 |    1.24 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  8.044 μs | 131.251 μs |  7.194 μs | 4.277 μs |  1.16 |    1.15 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  9.314 μs | 147.745 μs |  8.098 μs | 4.729 μs |  1.34 |    1.30 |    3 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 14.708 μs | 198.768 μs | 10.895 μs | 8.997 μs |  2.11 |    1.84 |    5 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  9.431 μs | 170.832 μs |  9.364 μs | 4.539 μs |  1.36 |    1.46 |    3 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  9.260 μs | 147.818 μs |  8.102 μs | 5.270 μs |  1.33 |    1.30 |    3 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         | 10.873 μs | 153.886 μs |  8.435 μs | 6.282 μs |  1.56 |    1.40 |    4 |     144 B |        2.57 |
