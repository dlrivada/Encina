```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.36GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.27 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                           | ShardCount | Mean      | Error      | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|-----------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          | **10.756 μs** | **309.366 μs** | **16.957 μs** | **1.111 μs** |  **1.00** |    **0.00** |    **5** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  5.058 μs | 134.690 μs |  7.383 μs | 1.192 μs |  3.63 |    6.20 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  5.141 μs | 122.790 μs |  6.731 μs | 1.793 μs |  3.69 |    5.78 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          |  5.835 μs | 150.155 μs |  8.231 μs | 1.382 μs |  4.18 |    6.96 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  8.289 μs | 184.920 μs | 10.136 μs | 2.924 μs |  5.94 |    8.85 |    3 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  5.872 μs | 148.144 μs |  8.120 μs | 1.673 μs |  4.21 |    6.90 |    2 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  5.041 μs | 131.303 μs |  7.197 μs | 1.011 μs |  3.61 |    6.07 |    1 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  8.857 μs | 228.652 μs | 12.533 μs | 2.173 μs |  6.35 |   10.59 |    4 |     144 B |        2.57 |
|                                  |            |           |            |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **4.984 μs** | **108.943 μs** |  **5.972 μs** | **2.124 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  5.762 μs | 151.146 μs |  8.285 μs | 1.262 μs |  3.02 |    5.22 |    3 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  3.752 μs |  90.675 μs |  4.970 μs | 1.121 μs |  1.97 |    3.19 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  5.492 μs | 121.617 μs |  6.666 μs | 2.123 μs |  2.88 |    4.37 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 15.323 μs | 290.014 μs | 15.897 μs | 7.752 μs |  8.04 |   10.91 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  5.708 μs | 118.945 μs |  6.520 μs | 2.223 μs |  3.00 |    4.34 |    2 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  4.684 μs |  91.681 μs |  5.025 μs | 2.094 μs |  2.46 |    3.41 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  4.974 μs | 102.890 μs |  5.640 μs | 2.023 μs |  2.61 |    3.77 |    2 |     144 B |        2.57 |
