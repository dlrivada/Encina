```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.26 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                           | ShardCount | Mean      | Error    | StdDev    | Median   | Ratio | RatioSD | Rank | Allocated | Alloc Ratio |
|--------------------------------- |----------- |----------:|---------:|----------:|---------:|------:|--------:|-----:|----------:|------------:|
| **&#39;Hash routing&#39;**                   | **3**          |  **8.093 μs** | **5.468 μs** |  **8.184 μs** | **2.524 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 3          |  7.316 μs | 5.657 μs |  8.467 μs | 1.633 μs |  2.16 |    3.15 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 3          |  7.255 μs | 5.152 μs |  7.712 μs | 1.988 μs |  2.14 |    2.91 |    1 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 3          |  8.331 μs | 5.371 μs |  8.039 μs | 2.834 μs |  2.46 |    3.10 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 3          |  9.446 μs | 5.428 μs |  8.124 μs | 3.981 μs |  2.79 |    3.22 |    3 |     408 B |        7.29 |
| GetAllShardIds                   | 3          |  9.212 μs | 6.712 μs | 10.047 μs | 2.784 μs |  2.72 |    3.77 |    2 |     104 B |        1.86 |
| GetShardConnectionString         | 3          |  7.934 μs | 5.330 μs |  7.977 μs | 2.518 μs |  2.34 |    3.05 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 3          |  9.331 μs | 5.703 μs |  8.536 μs | 3.595 μs |  2.75 |    3.33 |    3 |     144 B |        2.57 |
|                                  |            |           |          |           |          |       |         |      |           |             |
| **&#39;Hash routing&#39;**                   | **50**         |  **7.657 μs** | **4.454 μs** |  **6.666 μs** | **3.119 μs** |  **1.00** |    **0.00** |    **2** |      **56 B** |        **1.00** |
| &#39;Range routing&#39;                  | 50         |  6.596 μs | 4.859 μs |  7.272 μs | 2.048 μs |  1.57 |    2.11 |    1 |      48 B |        0.86 |
| &#39;Directory routing&#39;              | 50         |  7.037 μs | 4.460 μs |  6.676 μs | 2.664 μs |  1.68 |    1.99 |    2 |      24 B |        0.43 |
| &#39;Geo routing&#39;                    | 50         |  7.508 μs | 4.221 μs |  6.187 μs | 3.625 μs |  1.79 |    1.90 |    2 |      96 B |        1.71 |
| &#39;Hash routing (miss → re-route)&#39; | 50         | 10.723 μs | 4.542 μs |  6.798 μs | 6.354 μs |  2.56 |    2.27 |    4 |     408 B |        7.29 |
| GetAllShardIds                   | 50         |  7.403 μs | 4.756 μs |  6.971 μs | 3.105 μs |  1.77 |    2.08 |    2 |     480 B |        8.57 |
| GetShardConnectionString         | 50         |  8.611 μs | 5.564 μs |  8.327 μs | 3.300 μs |  2.05 |    2.47 |    2 |      64 B |        1.14 |
| &#39;Directory add + lookup&#39;         | 50         |  9.630 μs | 5.150 μs |  7.708 μs | 4.803 μs |  2.30 |    2.39 |    3 |     144 B |        2.57 |
