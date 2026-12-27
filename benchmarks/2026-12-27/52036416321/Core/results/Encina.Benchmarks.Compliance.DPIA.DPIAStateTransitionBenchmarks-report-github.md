```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Approve assessment&#39; | 2.427 μs | 0.0283 μs | 0.0415 μs |  1.00 |    0.00 |    3 | 0.0343 | 0.0305 |    1008 B |        1.00 |
| &#39;Reject assessment&#39;  | 1.569 μs | 0.0426 μs | 0.0637 μs |  0.65 |    0.03 |    2 | 0.0134 | 0.0114 |     400 B |        0.40 |
| &#39;Request revision&#39;   | 1.555 μs | 0.0413 μs | 0.0618 μs |  0.64 |    0.03 |    2 | 0.0134 | 0.0114 |     400 B |        0.40 |
| &#39;Expire assessment&#39;  | 1.316 μs | 0.0317 μs | 0.0474 μs |  0.54 |    0.02 |    1 | 0.0134 | 0.0114 |     384 B |        0.38 |
