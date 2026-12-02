```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.89 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error       | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   3.894 ns |   1.1178 ns |  0.0613 ns |   0.60 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   6.528 ns |   0.7275 ns |  0.0399 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 552.441 ns | 246.5133 ns | 13.5122 ns |  84.63 |    1.85 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 801.020 ns |  39.0931 ns |  2.1428 ns | 122.71 |    0.71 | 0.0296 |     504 B |       12.60 |
