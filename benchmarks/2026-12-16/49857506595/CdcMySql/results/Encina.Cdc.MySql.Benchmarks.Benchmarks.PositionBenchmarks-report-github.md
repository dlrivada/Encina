```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.08 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error     | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|----------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.203 ns |  2.232 ns | 0.1224 ns |   0.61 |    0.02 |      - |         - |        0.00 |
| CreateGtidPosition   |   6.900 ns |  1.188 ns | 0.0651 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 579.202 ns | 34.926 ns | 1.9144 ns |  83.95 |    0.73 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 914.309 ns | 39.770 ns | 2.1799 ns | 132.52 |    1.12 | 0.0296 |     504 B |       12.60 |
