```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.65 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3


```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error    | StdDev   | Median     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |-----------:|---------:|---------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Generate_TimestampRandomFormat | Job-YFEFPZ | 10             | Default     | 3           | 1,009.7 ns |  6.62 ns |  4.38 ns | 1,008.7 ns |  1.06 |    0.01 | 0.0076 |     151 B |        1.26 |
| Generate_ToString              | Job-YFEFPZ | 10             | Default     | 3           |   995.3 ns |  2.40 ns |  1.25 ns |   995.7 ns |  1.04 |    0.00 | 0.0114 |     216 B |        1.80 |
| Generate_UlidFormat            | Job-YFEFPZ | 10             | Default     | 3           |   955.9 ns |  4.70 ns |  2.79 ns |   956.7 ns |  1.00 |    0.00 | 0.0067 |     120 B |        1.00 |
| Generate_UuidV7Format          | Job-YFEFPZ | 10             | Default     | 3           |   858.4 ns |  6.94 ns |  4.13 ns |   860.2 ns |  0.90 |    0.00 | 0.0057 |      96 B |        0.80 |
| ExtractShardId_Ulid            | Job-YFEFPZ | 10             | Default     | 3           |   959.5 ns |  4.28 ns |  2.55 ns |   958.7 ns |  1.00 |    0.00 | 0.0057 |     120 B |        1.00 |
|                                |            |                |             |             |            |          |          |            |       |         |        |           |             |
| Generate_TimestampRandomFormat | MediumRun  | 15             | 2           | 10          | 1,009.1 ns |  4.34 ns |  6.22 ns | 1,007.3 ns |  1.05 |    0.01 | 0.0076 |     151 B |        1.26 |
| Generate_ToString              | MediumRun  | 15             | 2           | 10          | 1,015.5 ns | 15.69 ns | 23.00 ns | 1,031.0 ns |  1.06 |    0.02 | 0.0114 |     216 B |        1.80 |
| Generate_UlidFormat            | MediumRun  | 15             | 2           | 10          |   956.8 ns |  2.62 ns |  3.93 ns |   956.1 ns |  1.00 |    0.00 | 0.0067 |     120 B |        1.00 |
| Generate_UuidV7Format          | MediumRun  | 15             | 2           | 10          |   883.6 ns | 11.98 ns | 16.79 ns |   895.8 ns |  0.92 |    0.02 | 0.0057 |      96 B |        0.80 |
| ExtractShardId_Ulid            | MediumRun  | 15             | 2           | 10          |   945.5 ns | 13.05 ns | 19.53 ns |   945.9 ns |  0.99 |    0.02 | 0.0067 |     120 B |        1.00 |
