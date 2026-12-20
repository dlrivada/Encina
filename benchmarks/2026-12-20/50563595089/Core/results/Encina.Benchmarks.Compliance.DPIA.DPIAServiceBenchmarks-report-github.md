```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                   | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Create assessment (fast path)&#39;          | 1.380 μs | 0.0312 μs | 0.0466 μs |  1.00 |    0.00 |    2 | 0.0038 | 0.0019 |     464 B |        1.00 |
| &#39;Evaluate assessment (risk engine)&#39;      | 1.207 μs | 0.0357 μs | 0.0535 μs |  0.88 |    0.05 |    1 | 0.0038 | 0.0019 |     464 B |        1.00 |
| &#39;RequiresDPIA check (pipeline hot-path)&#39; | 1.168 μs | 0.0439 μs | 0.0657 μs |  0.85 |    0.06 |    1 | 0.0038 | 0.0029 |     336 B |        0.72 |
| &#39;Request DPO consultation&#39;               | 1.144 μs | 0.0304 μs | 0.0455 μs |  0.83 |    0.04 |    1 | 0.0038 | 0.0019 |     464 B |        1.00 |
