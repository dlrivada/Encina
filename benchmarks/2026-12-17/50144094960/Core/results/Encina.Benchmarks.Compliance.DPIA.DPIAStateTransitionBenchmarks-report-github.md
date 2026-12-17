```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean     | Error     | StdDev    | Ratio | RatioSD | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------- |---------:|----------:|----------:|------:|--------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Approve assessment&#39; | 2.118 μs | 2.0704 μs | 0.1135 μs |  1.00 |    0.00 |    2 | 0.0076 | 0.0038 |     944 B |        1.00 |
| &#39;Reject assessment&#39;  | 1.284 μs | 3.0221 μs | 0.1657 μs |  0.61 |    0.07 |    1 | 0.0038 | 0.0019 |     368 B |        0.39 |
| &#39;Request revision&#39;   | 1.247 μs | 2.1687 μs | 0.1189 μs |  0.59 |    0.06 |    1 | 0.0038 | 0.0019 |     368 B |        0.39 |
| &#39;Expire assessment&#39;  | 1.106 μs | 0.9530 μs | 0.0522 μs |  0.52 |    0.03 |    1 | 0.0038 | 0.0019 |     352 B |        0.37 |
