```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  4.398 ns |  0.0885 ns | 0.0049 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 24.403 ns | 11.7750 ns | 0.6454 ns |  5.55 |    0.13 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 25.508 ns |  3.5622 ns | 0.1953 ns |  5.80 |    0.04 | 0.0091 |     152 B |        6.33 |
