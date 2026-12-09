```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.39GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean     | Error     | StdDev    | Ratio | Rank | Gen0   | Gen1   | Allocated | Alloc Ratio |
|--------------------- |---------:|----------:|----------:|------:|-----:|-------:|-------:|----------:|------------:|
| &#39;Approve assessment&#39; | 2.414 μs | 0.3282 μs | 0.0180 μs |  1.00 |    2 | 0.0343 | 0.0305 |     944 B |        1.00 |
| &#39;Reject assessment&#39;  | 1.400 μs | 0.6210 μs | 0.0340 μs |  0.58 |    1 | 0.0134 | 0.0114 |     368 B |        0.39 |
| &#39;Request revision&#39;   | 1.379 μs | 0.5008 μs | 0.0275 μs |  0.57 |    1 | 0.0134 | 0.0114 |     368 B |        0.39 |
| &#39;Expire assessment&#39;  | 1.220 μs | 0.1214 μs | 0.0067 μs |  0.51 |    1 | 0.0134 | 0.0114 |     352 B |        0.37 |
