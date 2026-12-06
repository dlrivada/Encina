```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.11 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3


```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error    | StdDev   | Median     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |-----------:|---------:|---------:|-----------:|------:|--------:|-------:|----------:|------------:|
| Generate_TimestampRandomFormat | Job-YFEFPZ | 10             | Default     | 3           | 1,010.3 ns |  5.60 ns |  3.33 ns | 1,011.1 ns |  1.10 |    0.01 | 0.0076 |     151 B |        1.26 |
| Generate_ToString              | Job-YFEFPZ | 10             | Default     | 3           | 1,001.5 ns |  5.90 ns |  3.09 ns | 1,000.7 ns |  1.09 |    0.01 | 0.0114 |     216 B |        1.80 |
| Generate_UlidFormat            | Job-YFEFPZ | 10             | Default     | 3           |   917.9 ns |  5.96 ns |  3.94 ns |   918.7 ns |  1.00 |    0.00 | 0.0067 |     120 B |        1.00 |
| Generate_UuidV7Format          | Job-YFEFPZ | 10             | Default     | 3           |   881.3 ns |  2.88 ns |  1.71 ns |   880.4 ns |  0.96 |    0.00 | 0.0057 |      96 B |        0.80 |
| ExtractShardId_Ulid            | Job-YFEFPZ | 10             | Default     | 3           |   938.2 ns |  2.04 ns |  1.21 ns |   937.9 ns |  1.02 |    0.00 | 0.0067 |     120 B |        1.00 |
|                                |            |                |             |             |            |          |          |            |       |         |        |           |             |
| Generate_TimestampRandomFormat | MediumRun  | 15             | 2           | 10          | 1,019.0 ns |  2.03 ns |  2.97 ns | 1,018.3 ns |  1.09 |    0.02 | 0.0076 |     151 B |        1.26 |
| Generate_ToString              | MediumRun  | 15             | 2           | 10          |   996.5 ns |  5.91 ns |  8.85 ns |   995.6 ns |  1.06 |    0.02 | 0.0114 |     216 B |        1.80 |
| Generate_UlidFormat            | MediumRun  | 15             | 2           | 10          |   939.2 ns | 12.01 ns | 17.60 ns |   928.2 ns |  1.00 |    0.00 | 0.0067 |     120 B |        1.00 |
| Generate_UuidV7Format          | MediumRun  | 15             | 2           | 10          |   883.8 ns |  6.70 ns |  9.61 ns |   883.0 ns |  0.94 |    0.02 | 0.0057 |      96 B |        0.80 |
| ExtractShardId_Ulid            | MediumRun  | 15             | 2           | 10          |   978.6 ns |  2.10 ns |  2.94 ns |   977.6 ns |  1.04 |    0.02 | 0.0057 |     120 B |        1.00 |
