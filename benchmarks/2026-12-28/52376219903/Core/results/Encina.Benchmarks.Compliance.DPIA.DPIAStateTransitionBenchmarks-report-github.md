```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.77GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.16 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Approve assessment&#39; | 2.426 μs | 0.5650 μs | 0.0310 μs |  1.00 |    0.00 |    2 | 0.0343 | 0.0305 |     944 B |        1.00 |
| &#39;Reject assessment&#39;  | 1.427 μs | 0.6940 μs | 0.0380 μs |  0.59 |    0.02 |    1 | 0.0134 | 0.0114 |     368 B |        0.39 |
| &#39;Request revision&#39;   | 1.387 μs | 0.2537 μs | 0.0139 μs |  0.57 |    0.01 |    1 | 0.0134 | 0.0114 |     368 B |        0.39 |
| &#39;Expire assessment&#39;  | 1.212 μs | 0.2139 μs | 0.0117 μs |  0.50 |    0.01 |    1 | 0.0134 | 0.0114 |     352 B |        0.37 |
