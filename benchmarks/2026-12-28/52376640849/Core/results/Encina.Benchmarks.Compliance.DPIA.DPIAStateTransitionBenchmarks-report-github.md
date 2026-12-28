```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.19 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean     | Error    | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------- |---------:|---------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Approve assessment&#39; | 2.011 μs | 1.670 μs | 0.0915 μs |  1.00 |    0.00 |    2 | 0.0076 | 0.0038 |     944 B |        1.00 |
| &#39;Reject assessment&#39;  | 1.177 μs | 3.600 μs | 0.1974 μs |  0.59 |    0.09 |    1 | 0.0038 | 0.0019 |     368 B |        0.39 |
| &#39;Request revision&#39;   | 1.243 μs | 2.545 μs | 0.1395 μs |  0.62 |    0.07 |    1 | 0.0038 | 0.0019 |     368 B |        0.39 |
| &#39;Expire assessment&#39;  | 1.066 μs | 3.155 μs | 0.1729 μs |  0.53 |    0.08 |    1 | 0.0038 | 0.0019 |     352 B |        0.37 |
