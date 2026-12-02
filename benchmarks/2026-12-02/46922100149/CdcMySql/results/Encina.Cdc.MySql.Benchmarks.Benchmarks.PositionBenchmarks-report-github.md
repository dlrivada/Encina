```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.56GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.91 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error     | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.069 ns |  1.054 ns | 0.0578 ns |   0.55 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   7.369 ns |  1.809 ns | 0.0992 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 553.314 ns | 28.344 ns | 1.5537 ns |  75.10 |    0.90 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 824.162 ns | 36.508 ns | 2.0011 ns | 111.86 |    1.33 | 0.0296 |     504 B |       12.60 |
