```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Approve assessment&#39; | 2.121 μs | 0.0649 μs | 0.0971 μs |  1.00 |    0.00 |    2 | 0.0076 | 0.0038 |    1008 B |        1.00 |
| &#39;Reject assessment&#39;  | 1.456 μs | 0.2037 μs | 0.3049 μs |  0.69 |    0.15 |    1 | 0.0038 | 0.0019 |     400 B |        0.40 |
| &#39;Request revision&#39;   | 1.367 μs | 0.1780 μs | 0.2664 μs |  0.65 |    0.13 |    1 | 0.0038 | 0.0019 |     400 B |        0.40 |
| &#39;Expire assessment&#39;  | 1.177 μs | 0.1148 μs | 0.1609 μs |  0.56 |    0.08 |    1 | 0.0038 | 0.0019 |     384 B |        0.38 |
