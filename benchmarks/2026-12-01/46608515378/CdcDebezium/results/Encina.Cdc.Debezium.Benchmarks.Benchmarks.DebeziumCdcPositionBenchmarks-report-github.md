```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.65 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method         | Mean      | Error    | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------- |----------:|---------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreatePosition |  6.668 ns | 1.623 ns | 0.0889 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes      | 41.866 ns | 8.470 ns | 0.4643 ns |  6.28 |    0.09 | 0.0181 |     304 B |       12.67 |
| ToBytes        | 33.161 ns | 3.748 ns | 0.2054 ns |  4.97 |    0.06 | 0.0091 |     152 B |        6.33 |
