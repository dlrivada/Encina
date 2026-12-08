```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.39 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error      | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|-----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   3.867 ns |  0.2159 ns | 0.0118 ns |   0.60 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |   6.417 ns |  0.3067 ns | 0.0168 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 546.015 ns |  7.0782 ns | 0.3880 ns |  85.09 |    0.20 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 803.392 ns | 17.7454 ns | 0.9727 ns | 125.20 |    0.31 | 0.0296 |     504 B |       12.60 |
