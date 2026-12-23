```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.79 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  8.344 ns |  1.145 ns | 0.0627 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 56.659 ns | 23.260 ns | 1.2749 ns |  6.79 |    0.14 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 45.082 ns |  6.581 ns | 0.3607 ns |  5.40 |    0.05 | 0.0091 |     152 B |        6.33 |
