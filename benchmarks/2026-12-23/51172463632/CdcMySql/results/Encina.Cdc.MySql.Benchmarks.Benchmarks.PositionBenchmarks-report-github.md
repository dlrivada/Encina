```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.02 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method               | Mean       | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------- |-----------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| CompareFilePositions |   3.093 ns |   0.3420 ns | 0.0187 ns |   0.62 |    0.00 |      - |         - |        0.00 |
| CreateGtidPosition   |   4.998 ns |   0.5181 ns | 0.0284 ns |   1.00 |    0.00 | 0.0024 |      40 B |        1.00 |
| FromBytes            | 447.486 ns | 119.5089 ns | 6.5507 ns |  89.54 |    1.22 | 0.0410 |     688 B |       17.20 |
| ToBytes              | 610.315 ns |   5.6443 ns | 0.3094 ns | 122.12 |    0.60 | 0.0296 |     504 B |       12.60 |
