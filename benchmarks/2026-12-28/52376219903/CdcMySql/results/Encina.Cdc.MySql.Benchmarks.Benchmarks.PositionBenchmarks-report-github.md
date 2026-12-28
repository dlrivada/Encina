```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error       | StdDev     | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|------------:|-----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.155 ns |   0.6204 ns |  0.0340 ns |   0.62 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   6.709 ns |   0.7141 ns |  0.0391 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 573.125 ns |  13.9978 ns |  0.7673 ns |  85.42 |    0.44 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 799.209 ns | 342.7819 ns | 18.7890 ns | 119.12 |    2.50 | 0.0296 |     504 B |       12.60 |
