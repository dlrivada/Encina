```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.96GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Approve assessment&#39; | 2.020 μs | 0.0586 μs | 0.0878 μs |  1.00 |    0.00 |    2 | 0.0076 | 0.0038 |    1008 B |        1.00 |
| &#39;Reject assessment&#39;  | 1.390 μs | 0.1619 μs | 0.2424 μs |  0.69 |    0.12 |    1 | 0.0038 | 0.0019 |     400 B |        0.40 |
| &#39;Request revision&#39;   | 1.210 μs | 0.1345 μs | 0.2013 μs |  0.60 |    0.10 |    1 | 0.0038 | 0.0019 |     400 B |        0.40 |
| &#39;Expire assessment&#39;  | 1.248 μs | 0.0884 μs | 0.1323 μs |  0.62 |    0.07 |    1 | 0.0038 | 0.0019 |     384 B |        0.38 |
