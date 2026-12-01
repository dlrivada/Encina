```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.87 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   3.882 ns |  0.5243 ns | 0.0287 ns |   0.60 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   6.450 ns |  1.1587 ns | 0.0635 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 540.345 ns | 35.7564 ns | 1.9599 ns |  83.77 |    0.76 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 809.672 ns | 98.0342 ns | 5.3736 ns | 125.53 |    1.29 | 0.0296 |     504 B |       12.60 |
