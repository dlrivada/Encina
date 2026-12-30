```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.74 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   4.211 ns |   1.6391 ns | 0.0898 ns |   0.58 |    0.01 |      - |         - |        0.00 |
| CreateGtidPosition   |   7.283 ns |   0.5637 ns | 0.0309 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 574.145 ns |  84.0657 ns | 4.6079 ns |  78.84 |    0.62 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 790.570 ns | 102.6296 ns | 5.6255 ns | 108.56 |    0.78 | 0.0296 |     504 B |       12.60 |
